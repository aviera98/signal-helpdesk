using System.Text.Json;
using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Tickets.ChangeTicketStatus;

public sealed record ChangeTicketStatusCommand(Guid TicketId, TicketStatus Status) : ICommand<TicketDetailDto>;

internal sealed class ChangeTicketStatusCommandValidator : AbstractValidator<ChangeTicketStatusCommand>
{
    public ChangeTicketStatusCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty().WithErrorCode("Ticket.NotFound");
        RuleFor(x => x.Status).IsInEnum().WithErrorCode("Ticket.InvalidStatusTransition");
    }
}

internal sealed class ChangeTicketStatusCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangeTicketStatusCommand, TicketDetailDto>
{
    public async Task<Result<TicketDetailDto>> HandleAsync(
        ChangeTicketStatusCommand command,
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

        var isStaff = TicketMapper.IsStaff(currentUser.Role);
        if (!isStaff && ticket.RequesterId != currentUser.UserId.Value)
        {
            return Result.Failure<TicketDetailDto>(TicketErrors.AccessDenied);
        }

        var previousStatus = ticket.Status;
        var utcNow = DateTimeOffset.UtcNow;
        var transitionResult = ticket.ChangeStatus(command.Status, currentUser.UserId.Value, isStaff, utcNow);
        if (transitionResult.IsFailure)
        {
            return Result.Failure<TicketDetailDto>(transitionResult.Error);
        }

        if (previousStatus != command.Status)
        {
            ticketRepository.AddActivity(TicketActivity.Create(
                tenantContext.OrganizationId.Value,
                ticket.Id,
                currentUser.UserId.Value,
                TicketActivityType.StatusChanged,
                JsonSerializer.Serialize(new { from = previousStatus.ToString(), to = command.Status.ToString() }),
                utcNow));

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(TicketMapper.ToDetail(ticket));
    }
}
