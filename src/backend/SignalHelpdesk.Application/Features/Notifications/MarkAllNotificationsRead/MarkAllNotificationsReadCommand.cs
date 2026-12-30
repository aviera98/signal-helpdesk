using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Notifications.MarkAllNotificationsRead;

public sealed record MarkAllNotificationsReadCommand : ICommand;

internal sealed class MarkAllNotificationsReadCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<MarkAllNotificationsReadCommand>
{
    public async Task<Result> HandleAsync(
        MarkAllNotificationsReadCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved || !currentUser.UserId.HasValue)
        {
            return Result.Failure(OrganizationErrors.TenantNotResolved);
        }

        await notificationRepository.MarkAllAsReadForUserAsync(currentUser.UserId.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
