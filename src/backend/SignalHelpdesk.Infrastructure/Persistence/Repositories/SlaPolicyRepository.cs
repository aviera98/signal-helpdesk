using Microsoft.EntityFrameworkCore;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;

namespace SignalHelpdesk.Infrastructure.Persistence.Repositories;

internal sealed class SlaPolicyRepository(AppDbContext dbContext) : ISlaPolicyRepository
{
    public async Task<IReadOnlyList<SlaPolicy>> GetAllForCurrentTenantAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.SlaPolicies.ToListAsync(cancellationToken);

    public Task<SlaPolicy?> GetByPriorityForCurrentTenantAsync(
        TicketPriority priority,
        CancellationToken cancellationToken = default) =>
        dbContext.SlaPolicies.FirstOrDefaultAsync(p => p.Priority == priority, cancellationToken);

    public void AddRange(IEnumerable<SlaPolicy> policies) => dbContext.SlaPolicies.AddRange(policies);
}
