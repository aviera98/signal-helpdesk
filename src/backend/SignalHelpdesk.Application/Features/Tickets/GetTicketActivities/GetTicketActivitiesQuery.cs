using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Tickets.GetTicketActivities;

public sealed record GetTicketActivitiesQuery(Guid TicketId) : IQuery<IReadOnlyList<TicketActivityDto>>;

internal sealed class GetTicketActivitiesQueryHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository)
    : IQueryHandler<GetTicketActivitiesQuery, IReadOnlyList<TicketActivityDto>>
{
    public async Task<Result<IReadOnlyList<TicketActivityDto>>> HandleAsync(
        GetTicketActivitiesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved || !currentUser.UserId.HasValue)
        {
            return Result.Failure<IReadOnlyList<TicketActivityDto>>(OrganizationErrors.TenantNotResolved);
        }

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(query.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Result.Failure<IReadOnlyList<TicketActivityDto>>(TicketErrors.NotFound);
        }

        var isStaff = TicketMapper.IsStaff(currentUser.Role);
        if (!isStaff && ticket.RequesterId != currentUser.UserId.Value)
        {
            return Result.Failure<IReadOnlyList<TicketActivityDto>>(TicketErrors.AccessDenied);
        }

        var activities = await ticketRepository.GetActivitiesAsync(
            query.TicketId,
            includeInternalNotesActivity: isStaff,
            cancellationToken);

        IReadOnlyList<TicketActivityDto> dtos = activities
            .Select(a => new TicketActivityDto(
                a.Id,
                a.TicketId,
                a.Actor is null ? null : new TicketUserRefDto(a.Actor.Id, a.Actor.FullName, a.Actor.Email),
                a.ActivityType.ToString(),
                a.MetadataJson,
                a.CreatedAtUtc))
            .ToArray();

        return Result.Success(dtos);
    }
}
