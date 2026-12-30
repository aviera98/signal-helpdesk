using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Tickets.GetTicketComments;

public sealed record GetTicketCommentsQuery(Guid TicketId) : IQuery<IReadOnlyList<TicketCommentDto>>;

internal sealed class GetTicketCommentsQueryHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository)
    : IQueryHandler<GetTicketCommentsQuery, IReadOnlyList<TicketCommentDto>>
{
    public async Task<Result<IReadOnlyList<TicketCommentDto>>> HandleAsync(
        GetTicketCommentsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved || !currentUser.UserId.HasValue)
        {
            return Result.Failure<IReadOnlyList<TicketCommentDto>>(OrganizationErrors.TenantNotResolved);
        }

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(query.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Result.Failure<IReadOnlyList<TicketCommentDto>>(TicketErrors.NotFound);
        }

        var isStaff = TicketMapper.IsStaff(currentUser.Role);
        if (!isStaff && ticket.RequesterId != currentUser.UserId.Value)
        {
            return Result.Failure<IReadOnlyList<TicketCommentDto>>(TicketErrors.AccessDenied);
        }

        var comments = await ticketRepository.GetCommentsAsync(query.TicketId, includeInternal: isStaff, cancellationToken);

        IReadOnlyList<TicketCommentDto> dtos = comments
            .Select(c => new TicketCommentDto(
                c.Id,
                c.TicketId,
                new TicketUserRefDto(c.Author.Id, c.Author.FullName, c.Author.Email),
                c.Body,
                c.IsInternal,
                c.CreatedAtUtc))
            .ToArray();

        return Result.Success(dtos);
    }
}
