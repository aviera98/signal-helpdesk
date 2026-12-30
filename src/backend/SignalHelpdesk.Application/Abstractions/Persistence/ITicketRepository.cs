using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;

namespace SignalHelpdesk.Application.Abstractions.Persistence;

public sealed record TicketQueryFilter(
    TicketStatus? Status,
    TicketPriority? Priority,
    Guid? CategoryId,
    Guid? AssignedAgentId,
    Guid? RequesterId,
    string? Search,
    int Page,
    int PageSize);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public interface ITicketRepository
{
    Task<PagedResult<Ticket>> GetPagedForCurrentTenantAsync(
        TicketQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<Ticket?> GetByIdForCurrentTenantAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TicketComment>> GetCommentsAsync(
        Guid ticketId,
        bool includeInternal,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TicketActivity>> GetActivitiesAsync(
        Guid ticketId,
        bool includeInternalNotesActivity,
        CancellationToken cancellationToken = default);

    void Add(Ticket ticket);
    void AddComment(TicketComment comment);
    void AddActivity(TicketActivity activity);
}
