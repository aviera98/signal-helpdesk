using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Infrastructure.Tenancy;

namespace SignalHelpdesk.Infrastructure.Realtime;

[Authorize]
public sealed class HelpdeskHub(
    ITenantContext tenantContext,
    ITicketRepository ticketRepository,
    ITicketPresenceTracker presenceTracker)
    : Hub<IHelpdeskClient>
{
    public override async Task OnConnectedAsync()
    {
        var (userId, orgId, role, _) = ExtractIdentity();
        if (userId.HasValue && orgId.HasValue)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HelpdeskHubGroups.User(userId.Value));

            if (IsStaff(role))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, HelpdeskHubGroups.OrgStaff(orgId.Value));
            }
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var affectedRooms = await presenceTracker.RemoveConnectionAsync(Context.ConnectionId);
        foreach (var (orgId, ticketId, viewers) in affectedRooms)
        {
            await Clients.Group(HelpdeskHubGroups.TicketStaff(orgId, ticketId))
                .TicketPresenceUpdated(new TicketPresenceUpdatedPayload(ticketId, viewers));
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task<IReadOnlyList<TicketPresenceViewer>> JoinTicketRoom(Guid ticketId)
    {
        var (userId, orgId, role, fullName) = ExtractIdentity();
        if (!userId.HasValue || !orgId.HasValue || string.IsNullOrWhiteSpace(role))
        {
            throw new HubException("Auth.Unauthenticated");
        }

        // Bind the scoped TenantContext from the verified SignalR JWT claim before querying EF Core.
        tenantContext.SetTenant(orgId.Value);

        // Global Query Filter automatically blocks cross-tenant tickets!
        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(ticketId);
        if (ticket is null)
        {
            throw new HubException("Ticket.NotFound");
        }

        var isStaff = IsStaff(role);
        if (!isStaff && ticket.RequesterId != userId.Value)
        {
            throw new HubException("Ticket.AccessDenied");
        }

        if (isStaff)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HelpdeskHubGroups.TicketStaff(orgId.Value, ticketId));

            var viewer = new TicketPresenceViewer(userId.Value, fullName, role);
            var viewers = await presenceTracker.JoinTicketAsync(orgId.Value, ticketId, Context.ConnectionId, viewer);

            await Clients.Group(HelpdeskHubGroups.TicketStaff(orgId.Value, ticketId))
                .TicketPresenceUpdated(new TicketPresenceUpdatedPayload(ticketId, viewers));

            return viewers;
        }

        // Requesters only join the public ticket room — never internal notes or staff presence.
        await Groups.AddToGroupAsync(Context.ConnectionId, HelpdeskHubGroups.TicketPublic(orgId.Value, ticketId));
        return [];
    }

    public async Task LeaveTicketRoom(Guid ticketId)
    {
        var (_, orgId, role, _) = ExtractIdentity();
        if (!orgId.HasValue)
        {
            return;
        }

        if (IsStaff(role))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, HelpdeskHubGroups.TicketStaff(orgId.Value, ticketId));
            var viewers = await presenceTracker.LeaveTicketAsync(orgId.Value, ticketId, Context.ConnectionId);

            await Clients.Group(HelpdeskHubGroups.TicketStaff(orgId.Value, ticketId))
                .TicketPresenceUpdated(new TicketPresenceUpdatedPayload(ticketId, viewers));
        }
        else
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, HelpdeskHubGroups.TicketPublic(orgId.Value, ticketId));
        }
    }

    public async Task NotifyTyping(Guid ticketId, bool isTyping, bool isInternal = false)
    {
        var (userId, orgId, role, fullName) = ExtractIdentity();
        if (!userId.HasValue || !orgId.HasValue)
        {
            return;
        }

        var payload = new TicketTypingPayload(ticketId, userId.Value, fullName, isTyping);

        if (IsStaff(role))
        {
            await Clients.OthersInGroup(HelpdeskHubGroups.TicketStaff(orgId.Value, ticketId))
                .UserTyping(payload);

            // Show live typing indicator to Requesters only for Public Replies; never leak Internal Note typing.
            await Clients.Group(HelpdeskHubGroups.TicketPublic(orgId.Value, ticketId))
                .UserTyping(isInternal ? payload with { IsTyping = false } : payload);
        }
        else
        {
            await Clients.Group(HelpdeskHubGroups.TicketStaff(orgId.Value, ticketId))
                .UserTyping(payload);
        }
    }

    private (Guid? UserId, Guid? OrgId, string? Role, string FullName) ExtractIdentity()
    {
        var principal = Context.User;
        var rawUserId = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var rawOrgId = principal?.FindFirstValue(TenantContext.OrganizationClaimType);
        var role = principal?.FindFirstValue(ClaimTypes.Role) ?? principal?.FindFirstValue("role");
        var fullName = principal?.FindFirstValue(JwtRegisteredClaimNames.Name)
            ?? principal?.FindFirstValue(ClaimTypes.Name)
            ?? "User";

        Guid? userId = Guid.TryParse(rawUserId, out var u) ? u : null;
        Guid? orgId = Guid.TryParse(rawOrgId, out var o) ? o : null;

        return (userId, orgId, role, fullName);
    }

    private static bool IsStaff(string? role) =>
        role is not null && SystemRoles.Staff.Contains(role, StringComparer.Ordinal);
}
