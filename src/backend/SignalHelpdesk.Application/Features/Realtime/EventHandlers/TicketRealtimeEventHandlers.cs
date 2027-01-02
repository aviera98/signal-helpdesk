using SignalHelpdesk.Application.Abstractions.Caching;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Behaviors;
using SignalHelpdesk.Application.Features.Notifications;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Events;

namespace SignalHelpdesk.Application.Features.Realtime.EventHandlers;

/// <summary>
/// Handles <see cref="TicketCreatedDomainEvent"/> after persistence: records OpenTelemetry metrics,
/// invalidates the organization's cached dashboard summary, broadcasts real-time SignalR updates to staff,
/// and creates persistent + live notifications for all staff members (excluding the ticket creator).
/// </summary>
internal sealed class TicketCreatedRealtimeEventHandler(
    IOrganizationMemberRepository memberRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService,
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketCreatedDomainEvent>
{
    public async Task HandleAsync(TicketCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ApplicationTelemetry.TicketsCreatedCounter.Add(
            1,
            new KeyValuePair<string, object?>("priority", domainEvent.Priority.ToString()));

        await cacheService.RemoveAsync(CacheKeys.DashboardSummary(domainEvent.OrganizationId), cancellationToken);
        await realtimeNotifier.NotifyTicketCreatedAsync(
            domainEvent.OrganizationId,
            new TicketCreatedRealtimePayload(
                domainEvent.TicketId,
                domainEvent.Code,
                domainEvent.Title,
                domainEvent.Priority.ToString(),
                domainEvent.OccurredOnUtc),
            cancellationToken);
        await realtimeNotifier.NotifyDashboardInvalidatedAsync(domainEvent.OrganizationId, cancellationToken);

        var staffMembers = (await memberRepository.GetAllForCurrentTenantAsync(cancellationToken))
            .Where(m =>
                SystemRoles.Staff.Contains(m.Role, StringComparer.Ordinal) &&
                m.UserId != domainEvent.RequesterId)
            .ToArray();

        var createdNotifications = new List<Notification>(staffMembers.Length);
        foreach (var member in staffMembers)
        {
            var notification = Notification.Create(
                domainEvent.OrganizationId,
                member.UserId,
                domainEvent.TicketId,
                "TicketCreated",
                $"{domainEvent.Code} · {domainEvent.Priority}",
                domainEvent.Title,
                domainEvent.OccurredOnUtc);

            notificationRepository.Add(notification);
            createdNotifications.Add(notification);
        }

        if (createdNotifications.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            foreach (var notification in createdNotifications)
            {
                await realtimeNotifier.NotifyUserAsync(
                    notification.RecipientUserId,
                    NotificationDto.FromEntity(notification),
                    cancellationToken);
            }
        }
    }
}

/// <summary>
/// Invalidates the cached dashboard summary, broadcasts status transitions to staff and ticket rooms,
/// and notifies the requester when a staff member changes their ticket's status.
/// </summary>
internal sealed class TicketStatusChangedRealtimeEventHandler(
    ITicketRepository ticketRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService,
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketStatusChangedDomainEvent>
{
    public async Task HandleAsync(
        TicketStatusChangedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await cacheService.RemoveAsync(CacheKeys.DashboardSummary(domainEvent.OrganizationId), cancellationToken);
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
        await realtimeNotifier.NotifyDashboardInvalidatedAsync(domainEvent.OrganizationId, cancellationToken);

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

/// <summary>
/// Updates dashboard workload metrics, broadcasts assignment changes in real time,
/// and notifies the newly assigned agent (unless they self-assigned the ticket).
/// </summary>
internal sealed class TicketAssignedRealtimeEventHandler(
    ITicketRepository ticketRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService,
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketAssignedDomainEvent>
{
    public async Task HandleAsync(
        TicketAssignedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await cacheService.RemoveAsync(CacheKeys.DashboardSummary(domainEvent.OrganizationId), cancellationToken);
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
        await realtimeNotifier.NotifyDashboardInvalidatedAsync(domainEvent.OrganizationId, cancellationToken);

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

/// <summary>
/// Broadcasts new comments to the appropriate SignalR ticket rooms (strictly isolating internal notes
/// to <c>:staff</c>) and delivers persistent + live notifications:
/// staff reply -> requester; requester reply on assigned ticket -> assigned agent;
/// requester reply on unassigned ticket -> all organization staff.
/// </summary>
internal sealed class TicketCommentAddedRealtimeEventHandler(
    ITicketRepository ticketRepository,
    IOrganizationMemberRepository memberRepository,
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

        if (domainEvent.IsInternal)
        {
            return;
        }

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(domainEvent.TicketId, cancellationToken);
        if (ticket is null)
        {
            return;
        }

        var recipientIds = new List<Guid>();
        if (domainEvent.AuthorId != ticket.RequesterId)
        {
            recipientIds.Add(ticket.RequesterId);
        }
        else if (ticket.AssignedAgentId.HasValue && ticket.AssignedAgentId.Value != domainEvent.AuthorId)
        {
            recipientIds.Add(ticket.AssignedAgentId.Value);
        }
        else
        {
            var staffMembers = (await memberRepository.GetAllForCurrentTenantAsync(cancellationToken))
                .Where(m =>
                    SystemRoles.Staff.Contains(m.Role, StringComparer.Ordinal) &&
                    m.UserId != domainEvent.AuthorId);

            recipientIds.AddRange(staffMembers.Select(m => m.UserId));
        }

        if (recipientIds.Count == 0)
        {
            return;
        }

        var createdNotifications = new List<Notification>(recipientIds.Count);
        foreach (var recipientId in recipientIds.Distinct())
        {
            var notification = Notification.Create(
                domainEvent.OrganizationId,
                recipientId,
                ticket.Id,
                "TicketReplyReceived",
                ticket.Code,
                ticket.Title,
                domainEvent.OccurredOnUtc);

            notificationRepository.Add(notification);
            createdNotifications.Add(notification);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var notification in createdNotifications)
        {
            await realtimeNotifier.NotifyUserAsync(
                notification.RecipientUserId,
                NotificationDto.FromEntity(notification),
                cancellationToken);
        }
    }
}

/// <summary>
/// Invalidates cached SLA compliance metrics and broadcasts live <c>AtRisk</c>/<c>Breached</c>
/// alerts plus persistent notifications to all organization staff when a ticket's SLA degrades.
/// </summary>
internal sealed class TicketSlaStatusChangedRealtimeEventHandler(
    IOrganizationMemberRepository memberRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    ICacheService cacheService,
    IHelpdeskRealtimeNotifier realtimeNotifier)
    : IDomainEventHandler<TicketSlaStatusChangedDomainEvent>
{
    public async Task HandleAsync(
        TicketSlaStatusChangedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await cacheService.RemoveAsync(CacheKeys.DashboardSummary(domainEvent.OrganizationId), cancellationToken);
        await realtimeNotifier.NotifyDashboardInvalidatedAsync(domainEvent.OrganizationId, cancellationToken);

        if (domainEvent.NewStatus is not (SlaStatus.AtRisk or SlaStatus.Breached))
        {
            return;
        }

        ApplicationTelemetry.SlaAlertsCounter.Add(
            1,
            new KeyValuePair<string, object?>("sla_status", domainEvent.NewStatus.ToString()));

        await realtimeNotifier.NotifySlaAlertAsync(
            domainEvent.OrganizationId,
            new TicketSlaAlertRealtimePayload(
                domainEvent.TicketId,
                domainEvent.Code,
                domainEvent.NewStatus.ToString(),
                domainEvent.OccurredOnUtc),
            cancellationToken);

        var staffMembers = (await memberRepository.GetAllForCurrentTenantAsync(cancellationToken))
            .Where(m => SystemRoles.Staff.Contains(m.Role, StringComparer.Ordinal))
            .ToArray();

        var notifType = domainEvent.NewStatus == SlaStatus.Breached ? "SlaBreached" : "SlaAtRisk";
        var createdNotifications = new List<Notification>();

        foreach (var member in staffMembers)
        {
            var notification = Notification.Create(
                domainEvent.OrganizationId,
                member.UserId,
                domainEvent.TicketId,
                notifType,
                $"{domainEvent.Code} — SLA {domainEvent.NewStatus}",
                $"Ticket {domainEvent.Code} transitioned to SLA status {domainEvent.NewStatus}.",
                domainEvent.OccurredOnUtc);

            notificationRepository.Add(notification);
            createdNotifications.Add(notification);
        }

        if (createdNotifications.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            foreach (var n in createdNotifications)
            {
                await realtimeNotifier.NotifyUserAsync(
                    n.RecipientUserId,
                    NotificationDto.FromEntity(n),
                    cancellationToken);
            }
        }
    }
}
