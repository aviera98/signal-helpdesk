using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Abstractions.Persistence;

public interface INotificationRepository
{
    Task<IReadOnlyList<Notification>> GetForUserAsync(
        Guid recipientUserId,
        int limit = 30,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountForUserAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdForUserAsync(
        Guid notificationId,
        Guid recipientUserId,
        CancellationToken cancellationToken = default);

    Task MarkAllAsReadForUserAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken = default);

    void Add(Notification notification);
}
