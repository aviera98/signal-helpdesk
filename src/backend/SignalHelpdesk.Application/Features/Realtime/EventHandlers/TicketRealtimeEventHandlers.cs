using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Features.Notifications;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Events;

namespace SignalHelpdesk.Application.Features.Realtime.EventHandlers;

internal sealed class TicketCreatedRealtimeEventHandler(
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketCreatedDomainEvent>
{
    public Task HandleAsync(TicketCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        realtimeNotifier.NotifyTicketCreatedAsync(
            domainEvent.OrganizationId,
            new TicketCreatedRealtimePayload(
                domainEvent.TicketId,
                domainEvent.Code,
                domainEvent.Title,
                domainEvent.Priority.ToString(),
                domainEvent.OccurredOnUtc),
            cancellationToken);
}

internal sealed class TicketStatusChangedRealtimeEventHandler(
    ITicketRepository ticketRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketStatusChangedDomainEvent>
{
    public async Task HandleAsync(
        TicketStatusChangedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await realtimeNotifier.NotifyTicketUpdatedAsync(
            domainEvent.OrganizationId,
            domainEvent.TicketId,
            new TicketUpdatedRealtimePayload(
                domainEvent.TicketId,
                domainEvent.Code,
                "StatusChanged",
                domainEvent.NewStatus.ToString(),
                null,
                domainEvent.OccurredOnUtc),
            cancellationToken);

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(domainEvent.TicketId, cancellationToken);
        if (ticket is not null && ticket.RequesterId != domainEvent.ActorId)
        {
            var notification = Notification.Create(
                domainEvent.OrganizationId,
                ticket.RequesterId,
                ticket.Id,
                "TicketStatusChanged",
                $"{ticket.Code}: {domainEvent.NewStatus}",
                ticket.Title,
                domainEvent.OccurredOnUtc);

            notificationRepository.Add(notification);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyUserAsync(
                ticket.RequesterId,
                NotificationDto.FromEntity(notification),
                cancellationToken);
        }
    }
}

internal sealed class TicketAssignedRealtimeEventHandler(
    ITicketRepository ticketRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketAssignedDomainEvent>
{
    public async Task HandleAsync(
        TicketAssignedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await realtimeNotifier.NotifyTicketUpdatedAsync(
            domainEvent.OrganizationId,
            domainEvent.TicketId,
            new TicketUpdatedRealtimePayload(
                domainEvent.TicketId,
                domainEvent.Code,
                "Assigned",
                null,
                domainEvent.AssignedAgentId,
                domainEvent.OccurredOnUtc),
            cancellationToken);

        if (domainEvent.AssignedAgentId.HasValue && domainEvent.AssignedAgentId.Value != domainEvent.ActorId)
        {
            var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(domainEvent.TicketId, cancellationToken);
            if (ticket is not null)
            {
                var notification = Notification.Create(
                    domainEvent.OrganizationId,
                    domainEvent.AssignedAgentId.Value,
                    ticket.Id,
                    "TicketAssigned",
                    ticket.Code,
                    ticket.Title,
                    domainEvent.OccurredOnUtc);

                notificationRepository.Add(notification);
                await unitOfWork.SaveChangesAsync(cancellationToken);

                await realtimeNotifier.NotifyUserAsync(
                    domainEvent.AssignedAgentId.Value,
                    NotificationDto.FromEntity(notification),
                    cancellationToken);
            }
        }
    }
}

internal sealed class TicketCommentAddedRealtimeEventHandler(
    ITicketRepository ticketRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketCommentAddedDomainEvent>
{
    public async Task HandleAsync(
        TicketCommentAddedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await realtimeNotifier.NotifyTicketCommentAddedAsync(
            domainEvent.OrganizationId,
            domainEvent.TicketId,
            domainEvent.IsInternal,
            new TicketCommentRealtimePayload(
                domainEvent.TicketId,
                domainEvent.CommentId,
                domainEvent.AuthorId,
                domainEvent.IsInternal,
                domainEvent.OccurredOnUtc),
            cancellationToken);

        // Internal notes never notify requesters.
        if (domainEvent.IsInternal)
        {
            return;
        }

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(domainEvent.TicketId, cancellationToken);
        if (ticket is null)
        {
            return;
        }

        Guid? recipientId = null;
        if (domainEvent.AuthorId != ticket.RequesterId)
        {
            recipientId = ticket.RequesterId;
        }
        else if (ticket.AssignedAgentId.HasValue && ticket.AssignedAgentId.Value != domainEvent.AuthorId)
        {
            recipientId = ticket.AssignedAgentId.Value;
        }

        if (recipientId.HasValue)
        {
            var notification = Notification.Create(
                domainEvent.OrganizationId,
                recipientId.Value,
                ticket.Id,
                "TicketReplyReceived",
                ticket.Code,
                ticket.Title,
                domainEvent.OccurredOnUtc);

            notificationRepository.Add(notification);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyUserAsync(
                recipientId.Value,
                NotificationDto.FromEntity(notification),
                cancellationToken);
        }
    }
}
