using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Notifications.MarkNotificationRead;

public sealed record MarkNotificationReadCommand(Guid NotificationId) : ICommand;

internal sealed class MarkNotificationReadCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<MarkNotificationReadCommand>
{
    public async Task<Result> HandleAsync(
        MarkNotificationReadCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved || !currentUser.UserId.HasValue)
        {
            return Result.Failure(OrganizationErrors.TenantNotResolved);
        }

        var notification = await notificationRepository.GetByIdForUserAsync(
            command.NotificationId,
            currentUser.UserId.Value,
            cancellationToken);

        if (notification is null)
        {
            return Result.Failure(Error.NotFound("Notification.NotFound", "Notification not found."));
        }

        if (!notification.IsRead)
        {
            notification.MarkAsRead();
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
