using Microsoft.EntityFrameworkCore;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;

namespace SignalHelpdesk.Infrastructure.Persistence.Repositories;

/// <summary>
/// Tenant-scoped EF Core repository for tickets, comments, and immutable audit activities.
/// All queries automatically inherit <see cref="AppDbContext"/>'s fail-closed <c>OrganizationId</c> filter.
/// </summary>
internal sealed class TicketRepository(AppDbContext dbContext) : ITicketRepository
{
    public async Task<PagedResult<Ticket>> GetPagedForCurrentTenantAsync(
        TicketQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Requester)
            .Include(t => t.AssignedAgent)
            .AsQueryable();

        if (filter.Status.HasValue)
        {
            query = query.Where(t => t.Status == filter.Status.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == filter.Priority.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        }

        if (filter.AssignedAgentId.HasValue)
        {
            query = query.Where(t => t.AssignedAgentId == filter.AssignedAgentId.Value);
        }

        if (filter.RequesterId.HasValue)
        {
            query = query.Where(t => t.RequesterId == filter.RequesterId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(t =>
                t.Code.ToLower().Contains(term) ||
                t.Title.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(t => t.UpdatedAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Ticket>(items, totalCount, filter.Page, filter.PageSize);
    }

    public Task<Ticket?> GetByIdForCurrentTenantAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default) =>
        dbContext.Tickets
            .Include(t => t.Category)
            .Include(t => t.Requester)
            .Include(t => t.AssignedAgent)
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

    public async Task<IReadOnlyList<TicketComment>> GetCommentsAsync(
        Guid ticketId,
        bool includeInternal,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.TicketComments
            .AsNoTracking()
            .Include(c => c.Author)
            .Where(c => c.TicketId == ticketId);

        // SQL-level internal note isolation: requesters never receive internal staff notes over the wire.
        if (!includeInternal)
        {
            query = query.Where(c => !c.IsInternal);
        }

        return await query
            .OrderBy(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TicketActivity>> GetActivitiesAsync(
        Guid ticketId,
        bool includeInternalNotesActivity,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.TicketActivities
            .AsNoTracking()
            .Include(a => a.Actor)
            .Where(a => a.TicketId == ticketId);

        // Hide internal-note creation audit entries from requesters so internal staff discussions stay confidential.
        if (!includeInternalNotesActivity)
        {
            query = query.Where(a => a.ActivityType != TicketActivityType.InternalNoteAdded);
        }

        return await query
            .OrderBy(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public void Add(Ticket ticket) => dbContext.Tickets.Add(ticket);
    public void AddComment(TicketComment comment) => dbContext.TicketComments.Add(comment);
    public void AddActivity(TicketActivity activity) => dbContext.TicketActivities.Add(activity);
}
