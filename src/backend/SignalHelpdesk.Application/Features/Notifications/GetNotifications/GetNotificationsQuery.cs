using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Notifications.GetNotifications;

public sealed record GetNotificationsQuery(int Limit = 30) : IQuery<NotificationsListResponse>;

internal sealed class GetNotificationsQueryHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    INotificationRepository notificationRepository)
    : IQueryHandler<GetNotificationsQuery, NotificationsListResponse>
{
    public async Task<Result<NotificationsListResponse>> HandleAsync(
        GetNotificationsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved || !currentUser.UserId.HasValue)
        {
            return Result.Failure<NotificationsListResponse>(OrganizationErrors.TenantNotResolved);
        }

        var limit = Math.Clamp(query.Limit, 1, 100);
        var items = await notificationRepository.GetForUserAsync(currentUser.UserId.Value, limit, cancellationToken);
        var unreadCount = await notificationRepository.GetUnreadCountForUserAsync(currentUser.UserId.Value, cancellationToken);

        return Result.Success(new NotificationsListResponse(
            items.Select(NotificationDto.FromEntity).ToArray(),
            unreadCount));
    }
}
