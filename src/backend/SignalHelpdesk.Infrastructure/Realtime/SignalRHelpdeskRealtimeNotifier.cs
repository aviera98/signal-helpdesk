using Microsoft.AspNetCore.SignalR;
using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Features.Notifications;

namespace SignalHelpdesk.Infrastructure.Realtime;

internal sealed class SignalRHelpdeskRealtimeNotifier(
    IHubContext<HelpdeskHub, IHelpdeskClient> hubContext)
    : IHelpdeskRealtimeNotifier
{
    public Task NotifyTicketCreatedAsync(
        Guid organizationId,
        TicketCreatedRealtimePayload payload,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients.Group(HelpdeskHubGroups.OrgStaff(organizationId)).TicketCreated(payload);

    public async Task NotifyTicketUpdatedAsync(
        Guid organizationId,
        Guid ticketId,
        TicketUpdatedRealtimePayload payload,
        CancellationToken cancellationToken = default)
    {
        await hubContext.Clients.Groups([
            HelpdeskHubGroups.OrgStaff(organizationId),
            HelpdeskHubGroups.TicketStaff(organizationId, ticketId),
            HelpdeskHubGroups.TicketPublic(organizationId, ticketId)
        ]).TicketUpdated(payload);
    }

    public async Task NotifyTicketCommentAddedAsync(
        Guid organizationId,
        Guid ticketId,
        bool isInternal,
        TicketCommentRealtimePayload payload,
        CancellationToken cancellationToken = default)
    {
        if (isInternal)
        {
            // Strict isolation: internal notes are ONLY emitted to the staff ticket room.
            await hubContext.Clients
                .Group(HelpdeskHubGroups.TicketStaff(organizationId, ticketId))
                .TicketCommentAdded(payload);
            return;
        }

        await hubContext.Clients.Groups([
            HelpdeskHubGroups.TicketStaff(organizationId, ticketId),
            HelpdeskHubGroups.TicketPublic(organizationId, ticketId)
        ]).TicketCommentAdded(payload);
    }

    public Task NotifyUserAsync(
        Guid userId,
        NotificationDto notification,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients.Group(HelpdeskHubGroups.User(userId)).NotificationReceived(notification);

    public Task NotifySlaAlertAsync(
        Guid organizationId,
        TicketSlaAlertRealtimePayload payload,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients.Group(HelpdeskHubGroups.OrgStaff(organizationId)).SlaAlert(payload);

    public Task NotifyDashboardInvalidatedAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients.Group(HelpdeskHubGroups.OrgStaff(organizationId)).DashboardInvalidated();
}
