using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Tickets.GetTicketById;

public sealed record GetTicketByIdQuery(Guid TicketId) : IQuery<TicketDetailDto>;

internal sealed class GetTicketByIdQueryHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository)
    : IQueryHandler<GetTicketByIdQuery, TicketDetailDto>
{
    public async Task<Result<TicketDetailDto>> HandleAsync(
        GetTicketByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved || !currentUser.UserId.HasValue)
        {
            return Result.Failure<TicketDetailDto>(OrganizationErrors.TenantNotResolved);
        }

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(query.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Result.Failure<TicketDetailDto>(TicketErrors.NotFound);
        }

        if (!TicketMapper.IsStaff(currentUser.Role) && ticket.RequesterId != currentUser.UserId.Value)
        {
            return Result.Failure<TicketDetailDto>(TicketErrors.AccessDenied);
        }

        return Result.Success(TicketMapper.ToDetail(ticket));
    }
}
