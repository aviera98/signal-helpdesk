using System.Text.Json;
using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Caching;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Tickets.ChangeTicketPriority;

public sealed record ChangeTicketPriorityCommand(Guid TicketId, TicketPriority Priority) : ICommand<TicketDetailDto>;

internal sealed class ChangeTicketPriorityCommandValidator : AbstractValidator<ChangeTicketPriorityCommand>
{
    public ChangeTicketPriorityCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty().WithErrorCode("Ticket.NotFound");
        RuleFor(x => x.Priority).IsInEnum().WithErrorCode("Ticket.PriorityInvalid");
    }
}

internal sealed class ChangeTicketPriorityCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository,
    ISlaPolicyRepository slaPolicyRepository,
    ICacheService cacheService,
    IHelpdeskRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangeTicketPriorityCommand, TicketDetailDto>
{
    public async Task<Result<TicketDetailDto>> HandleAsync(
        ChangeTicketPriorityCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.OrganizationId.HasValue || !currentUser.UserId.HasValue)
        {
            return Result.Failure<TicketDetailDto>(OrganizationErrors.TenantNotResolved);
        }

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(command.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Result.Failure<TicketDetailDto>(TicketErrors.NotFound);
        }

        var previousPriority = ticket.Priority;
        if (previousPriority != command.Priority)
        {
            var utcNow = DateTimeOffset.UtcNow;
            ticket.ChangePriority(command.Priority, utcNow);

            var slaPolicy = await slaPolicyRepository.GetByPriorityForCurrentTenantAsync(command.Priority, cancellationToken);
            if (slaPolicy is not null)
            {
                ticket.ApplySlaPolicy(slaPolicy);
            }

            ticketRepository.AddActivity(TicketActivity.Create(
                tenantContext.OrganizationId.Value,
                ticket.Id,
                currentUser.UserId.Value,
                TicketActivityType.PriorityChanged,
                JsonSerializer.Serialize(new { from = previousPriority.ToString(), to = command.Priority.ToString() }),
                utcNow));

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await cacheService.RemoveAsync(CacheKeys.DashboardSummary(tenantContext.OrganizationId.Value), cancellationToken);
            await realtimeNotifier.NotifyDashboardInvalidatedAsync(tenantContext.OrganizationId.Value, cancellationToken);
        }

        return Result.Success(TicketMapper.ToDetail(ticket));
    }
}
