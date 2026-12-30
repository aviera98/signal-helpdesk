using SignalHelpdesk.Application.Features.Notifications;

namespace SignalHelpdesk.Application.Abstractions.Realtime;

public sealed record TicketCreatedRealtimePayload(
    Guid TicketId,
    string Code,
    string Title,
    string Priority,
    DateTimeOffset OccurredOnUtc);

public sealed record TicketUpdatedRealtimePayload(
    Guid TicketId,
    string Code,
    string ChangeType,
    string? NewStatus,
    Guid? AssignedAgentId,
    DateTimeOffset OccurredOnUtc);

public sealed record TicketCommentRealtimePayload(
    Guid TicketId,
    Guid CommentId,
    Guid AuthorId,
    bool IsInternal,
    DateTimeOffset OccurredOnUtc);

public sealed record TicketPresenceViewer(
    Guid UserId,
    string FullName,
    string Role);

public sealed record TicketPresenceUpdatedPayload(
    Guid TicketId,
    IReadOnlyList<TicketPresenceViewer> Viewers);

public sealed record TicketTypingPayload(
    Guid TicketId,
    Guid UserId,
    string FullName,
    bool IsTyping);

public sealed record TicketSlaAlertRealtimePayload(
    Guid TicketId,
    string Code,
    string SlaStatus,
    DateTimeOffset OccurredOnUtc);

public interface IHelpdeskRealtimeNotifier
{
    Task NotifyTicketCreatedAsync(
        Guid organizationId,
        TicketCreatedRealtimePayload payload,
        CancellationToken cancellationToken = default);

    Task NotifyTicketUpdatedAsync(
        Guid organizationId,
        Guid ticketId,
        TicketUpdatedRealtimePayload payload,
        CancellationToken cancellationToken = default);

    Task NotifyTicketCommentAddedAsync(
        Guid organizationId,
        Guid ticketId,
        bool isInternal,
        TicketCommentRealtimePayload payload,
        CancellationToken cancellationToken = default);

    Task NotifyUserAsync(
        Guid userId,
        NotificationDto notification,
        CancellationToken cancellationToken = default);

    Task NotifySlaAlertAsync(
        Guid organizationId,
        TicketSlaAlertRealtimePayload payload,
        CancellationToken cancellationToken = default);

    Task NotifyDashboardInvalidatedAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);
}
