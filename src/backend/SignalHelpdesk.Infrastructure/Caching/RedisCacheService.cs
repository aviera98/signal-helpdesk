using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using SignalHelpdesk.Application.Abstractions.Caching;
using StackExchange.Redis;

namespace SignalHelpdesk.Infrastructure.Caching;

/// <summary>
/// Distributed cache backed by Redis when connected, transparently falling back to in-process
/// <see cref="IMemoryCache"/> for single-instance free-tier deployments running without Redis.
/// </summary>
internal sealed class RedisCacheService(
    IMemoryCache memoryCache,
    IConnectionMultiplexer? redis = null)
    : ICacheService
{
    private const string KeyPrefix = "signal-helpdesk:";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private bool UseRedis => redis is { IsConnected: true };

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        var fullKey = KeyPrefix + key;

        if (UseRedis)
        {
            var value = await redis!.GetDatabase().StringGetAsync(fullKey);
            return value.HasValue ? JsonSerializer.Deserialize<T>(value.ToString(), SerializerOptions) : null;
        }

        return memoryCache.TryGetValue(fullKey, out T? cached) ? cached : null;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default)
        where T : class
    {
        var fullKey = KeyPrefix + key;

        if (UseRedis)
        {
            var serialized = JsonSerializer.Serialize(value, SerializerOptions);
            await redis!.GetDatabase().StringSetAsync(fullKey, serialized, ttl);
            return;
        }

        memoryCache.Set(fullKey, value, ttl);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullKey = KeyPrefix + key;

        if (UseRedis)
        {
            await redis!.GetDatabase().KeyDeleteAsync(fullKey);
            return;
        }

        memoryCache.Remove(fullKey);
    }
}
