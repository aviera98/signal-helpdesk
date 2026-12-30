using System.Collections.Concurrent;
using System.Text.Json;
using SignalHelpdesk.Application.Abstractions.Realtime;
using StackExchange.Redis;

namespace SignalHelpdesk.Infrastructure.Realtime;

/// <summary>
/// Tracks live staff viewers per ticket for Agent Collision Detection.
/// Uses Redis hashes with TTL when a Redis connection is available, falling back
/// cleanly to an in-memory store for isolated local/test environments.
/// </summary>
internal sealed class RedisTicketPresenceTracker(IConnectionMultiplexer? redis = null) : ITicketPresenceTracker
{
    private static readonly TimeSpan PresenceTtl = TimeSpan.FromMinutes(20);

    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, TicketPresenceViewer>> _roomConnections = new();
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, (Guid OrgId, Guid TicketId)>> _connectionRooms = new();

    private bool UseRedis => redis is { IsConnected: true };

    private static string RoomKey(Guid orgId, Guid ticketId) => $"signal-helpdesk:presence:org:{orgId}:ticket:{ticketId}";
    private static string ConnKey(string connectionId) => $"signal-helpdesk:presence:conn:{connectionId}";

    public async Task<IReadOnlyList<TicketPresenceViewer>> JoinTicketAsync(
        Guid organizationId,
        Guid ticketId,
        string connectionId,
        TicketPresenceViewer viewer,
        CancellationToken cancellationToken = default)
    {
        if (UseRedis)
        {
            var db = redis!.GetDatabase();
            var roomKey = RoomKey(organizationId, ticketId);
            var connKey = ConnKey(connectionId);

            await db.HashSetAsync(roomKey, connectionId, JsonSerializer.Serialize(viewer));
            await db.KeyExpireAsync(roomKey, PresenceTtl);

            await db.SetAddAsync(connKey, $"{organizationId}|{ticketId}");
            await db.KeyExpireAsync(connKey, PresenceTtl);

            return await ReadRedisViewersAsync(db, roomKey);
        }

        var localRoomKey = RoomKey(organizationId, ticketId);
        var room = _roomConnections.GetOrAdd(localRoomKey, _ => new ConcurrentDictionary<string, TicketPresenceViewer>());
        room[connectionId] = viewer;

        var connRooms = _connectionRooms.GetOrAdd(connectionId, _ => new ConcurrentDictionary<string, (Guid, Guid)>());
        connRooms[localRoomKey] = (organizationId, ticketId);

        return DeduplicateViewers(room.Values);
    }

    public async Task<IReadOnlyList<TicketPresenceViewer>> LeaveTicketAsync(
        Guid organizationId,
        Guid ticketId,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        if (UseRedis)
        {
            var db = redis!.GetDatabase();
            var roomKey = RoomKey(organizationId, ticketId);
            var connKey = ConnKey(connectionId);

            await db.HashDeleteAsync(roomKey, connectionId);
            await db.SetRemoveAsync(connKey, $"{organizationId}|{ticketId}");

            return await ReadRedisViewersAsync(db, roomKey);
        }

        var localRoomKey = RoomKey(organizationId, ticketId);
        if (_connectionRooms.TryGetValue(connectionId, out var connRooms))
        {
            connRooms.TryRemove(localRoomKey, out _);
        }

        if (_roomConnections.TryGetValue(localRoomKey, out var room))
        {
            room.TryRemove(connectionId, out _);
            var viewers = DeduplicateViewers(room.Values);
            if (room.IsEmpty)
            {
                _roomConnections.TryRemove(localRoomKey, out _);
            }
            return viewers;
        }

        return [];
    }

    public async Task<IReadOnlyList<(Guid OrganizationId, Guid TicketId, IReadOnlyList<TicketPresenceViewer> Viewers)>> RemoveConnectionAsync(
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        var results = new List<(Guid, Guid, IReadOnlyList<TicketPresenceViewer>)>();

        if (UseRedis)
        {
            var db = redis!.GetDatabase();
            var connKey = ConnKey(connectionId);
            var members = await db.SetMembersAsync(connKey);
            await db.KeyDeleteAsync(connKey);

            foreach (var member in members)
            {
                var parts = member.ToString().Split('|');
                if (parts.Length == 2 && Guid.TryParse(parts[0], out var orgId) && Guid.TryParse(parts[1], out var ticketId))
                {
                    var roomKey = RoomKey(orgId, ticketId);
                    await db.HashDeleteAsync(roomKey, connectionId);
                    var viewers = await ReadRedisViewersAsync(db, roomKey);
                    results.Add((orgId, ticketId, viewers));
                }
            }

            return results;
        }

        if (_connectionRooms.TryRemove(connectionId, out var rooms))
        {
            foreach (var (roomKey, (orgId, ticketId)) in rooms)
            {
                if (_roomConnections.TryGetValue(roomKey, out var room))
                {
                    room.TryRemove(connectionId, out _);
                    var viewers = DeduplicateViewers(room.Values);
                    if (room.IsEmpty)
                    {
                        _roomConnections.TryRemove(roomKey, out _);
                    }
                    results.Add((orgId, ticketId, viewers));
                }
            }
        }

        return results;
    }

    public async Task<IReadOnlyList<TicketPresenceViewer>> GetViewersAsync(
        Guid organizationId,
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        if (UseRedis)
        {
            var db = redis!.GetDatabase();
            return await ReadRedisViewersAsync(db, RoomKey(organizationId, ticketId));
        }

        return _roomConnections.TryGetValue(RoomKey(organizationId, ticketId), out var room)
            ? DeduplicateViewers(room.Values)
            : [];
    }

    private static async Task<IReadOnlyList<TicketPresenceViewer>> ReadRedisViewersAsync(IDatabase db, string roomKey)
    {
        var entries = await db.HashGetAllAsync(roomKey);
        var viewers = new List<TicketPresenceViewer>(entries.Length);
        foreach (var entry in entries)
        {
            if (entry.Value.HasValue)
            {
                var viewer = JsonSerializer.Deserialize<TicketPresenceViewer>(entry.Value.ToString());
                if (viewer is not null)
                {
                    viewers.Add(viewer);
                }
            }
        }
        return DeduplicateViewers(viewers);
    }

    private static IReadOnlyList<TicketPresenceViewer> DeduplicateViewers(IEnumerable<TicketPresenceViewer> viewers) =>
        viewers
            .GroupBy(v => v.UserId)
            .Select(g => g.First())
            .OrderBy(v => v.FullName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
