using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Features.Notifications;

namespace SignalHelpdesk.Infrastructure.Realtime;

public static class HelpdeskHubGroups
{
    public static string OrgStaff(Guid organizationId) => $"org:{organizationId}:staff";
    public static string User(Guid userId) => $"user:{userId}";
    public static string TicketPublic(Guid organizationId, Guid ticketId) => $"org:{organizationId}:ticket:{ticketId}:public";
    public static string TicketStaff(Guid organizationId, Guid ticketId) => $"org:{organizationId}:ticket:{ticketId}:staff";
}

public interface IHelpdeskClient
{
    Task TicketCreated(TicketCreatedRealtimePayload payload);
    Task TicketUpdated(TicketUpdatedRealtimePayload payload);
    Task TicketCommentAdded(TicketCommentRealtimePayload payload);
    Task NotificationReceived(NotificationDto notification);
    Task TicketPresenceUpdated(TicketPresenceUpdatedPayload payload);
    Task UserTyping(TicketTypingPayload payload);
    Task SlaAlert(TicketSlaAlertRealtimePayload payload);
    Task DashboardInvalidated();
}
