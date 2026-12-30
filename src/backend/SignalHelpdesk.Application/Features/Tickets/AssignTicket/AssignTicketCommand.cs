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

namespace SignalHelpdesk.Application.Features.Tickets.AssignTicket;

public sealed record AssignTicketCommand(Guid TicketId, Guid? AssignedAgentId) : ICommand<TicketDetailDto>;

internal sealed class AssignTicketCommandValidator : AbstractValidator<AssignTicketCommand>
{
    public AssignTicketCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty().WithErrorCode("Ticket.NotFound");
    }
}

internal sealed class AssignTicketCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository,
    IOrganizationMemberRepository memberRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AssignTicketCommand, TicketDetailDto>
{
    public async Task<Result<TicketDetailDto>> HandleAsync(
        AssignTicketCommand command,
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

        string? assigneeName = null;
        if (command.AssignedAgentId.HasValue)
        {
            var members = await memberRepository.GetAllForCurrentTenantAsync(cancellationToken);
            var targetMember = members.FirstOrDefault(m => m.UserId == command.AssignedAgentId.Value);
            if (targetMember is null || !TicketMapper.IsStaff(targetMember.Role))
            {
                return Result.Failure<TicketDetailDto>(TicketErrors.AssigneeNotStaff);
            }

            assigneeName = targetMember.User.FullName;
        }

        var utcNow = DateTimeOffset.UtcNow;
        ticket.Assign(command.AssignedAgentId, currentUser.UserId.Value, utcNow);

        var activityType = command.AssignedAgentId.HasValue
            ? TicketActivityType.Assigned
            : TicketActivityType.Unassigned;

        ticketRepository.AddActivity(TicketActivity.Create(
            tenantContext.OrganizationId.Value,
            ticket.Id,
            currentUser.UserId.Value,
            activityType,
            JsonSerializer.Serialize(new { assignedAgentId = command.AssignedAgentId, assigneeName }),
            utcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var hydrated = await ticketRepository.GetByIdForCurrentTenantAsync(ticket.Id, cancellationToken);
        return Result.Success(TicketMapper.ToDetail(hydrated!));
    }
}
