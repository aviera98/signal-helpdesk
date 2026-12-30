using Microsoft.EntityFrameworkCore;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Infrastructure.Persistence.Repositories;

internal sealed class NotificationRepository(AppDbContext dbContext) : INotificationRepository
{
    public async Task<IReadOnlyList<Notification>> GetForUserAsync(
        Guid recipientUserId,
        int limit = 30,
        CancellationToken cancellationToken = default) =>
        await dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == recipientUserId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public Task<int> GetUnreadCountForUserAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.RecipientUserId == recipientUserId && !n.IsRead, cancellationToken);

    public Task<Notification?> GetByIdForUserAsync(
        Guid notificationId,
        Guid recipientUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == recipientUserId, cancellationToken);

    public async Task MarkAllAsReadForUserAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken = default)
    {
        var unread = await dbContext.Notifications
            .Where(n => n.RecipientUserId == recipientUserId && !n.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var item in unread)
        {
            item.MarkAsRead();
        }
    }

    public void Add(Notification notification) => dbContext.Notifications.Add(notification);
}
