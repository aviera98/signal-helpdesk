using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Features.Notifications;

public sealed record NotificationDto(
    Guid Id,
    Guid? TicketId,
    string Type,
    string Title,
    string Message,
    bool IsRead,
    DateTimeOffset CreatedAtUtc)
{
    public static NotificationDto FromEntity(Notification entity) =>
        new(
            entity.Id,
            entity.TicketId,
            entity.Type,
            entity.Title,
            entity.Message,
            entity.IsRead,
            entity.CreatedAtUtc);
}

public sealed record NotificationsListResponse(
    IReadOnlyList<NotificationDto> Items,
    int UnreadCount);
