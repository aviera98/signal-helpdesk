using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;

namespace SignalHelpdesk.Application.Abstractions.Persistence;

public interface ISlaPolicyRepository
{
    Task<IReadOnlyList<SlaPolicy>> GetAllForCurrentTenantAsync(CancellationToken cancellationToken = default);
    Task<SlaPolicy?> GetByPriorityForCurrentTenantAsync(TicketPriority priority, CancellationToken cancellationToken = default);
    void AddRange(IEnumerable<SlaPolicy> policies);
}
