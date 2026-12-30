using Microsoft.EntityFrameworkCore;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Infrastructure.Persistence.Repositories;

internal sealed class OrganizationRepository(AppDbContext dbContext) : IOrganizationRepository
{
    public Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        dbContext.Organizations.AsNoTracking().AnyAsync(o => o.Slug == slug, cancellationToken);

    public Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Organizations.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public void Add(Organization organization) => dbContext.Organizations.Add(organization);
}
