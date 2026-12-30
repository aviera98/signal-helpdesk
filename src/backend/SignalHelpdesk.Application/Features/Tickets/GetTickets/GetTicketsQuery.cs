using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Tickets.GetTickets;

public sealed record GetTicketsQuery(
    TicketStatus? Status,
    TicketPriority? Priority,
    Guid? CategoryId,
    Guid? AssignedAgentId,
    string? Search,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedTicketsResponse>;

internal sealed class GetTicketsQueryHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository)
    : IQueryHandler<GetTicketsQuery, PagedTicketsResponse>
{
    public async Task<Result<PagedTicketsResponse>> HandleAsync(
        GetTicketsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved || !currentUser.UserId.HasValue)
        {
            return Result.Failure<PagedTicketsResponse>(OrganizationErrors.TenantNotResolved);
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var isStaff = TicketMapper.IsStaff(currentUser.Role);

        // Requesters are strictly restricted to their own tickets.
        var requesterScope = isStaff ? (Guid?)null : currentUser.UserId.Value;

        var filter = new TicketQueryFilter(
            query.Status,
            query.Priority,
            query.CategoryId,
            query.AssignedAgentId,
            requesterScope,
            query.Search,
            page,
            pageSize);

        var paged = await ticketRepository.GetPagedForCurrentTenantAsync(filter, cancellationToken);
        var items = paged.Items.Select(TicketMapper.ToListItem).ToArray();
        var totalPages = paged.TotalCount == 0 ? 1 : (int)Math.Ceiling(paged.TotalCount / (double)pageSize);

        return Result.Success(new PagedTicketsResponse(items, paged.TotalCount, page, pageSize, totalPages));
    }
}
