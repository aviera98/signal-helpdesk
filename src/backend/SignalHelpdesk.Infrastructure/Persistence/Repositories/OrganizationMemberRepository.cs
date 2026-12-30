using Microsoft.EntityFrameworkCore;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Infrastructure.Persistence.Repositories;

internal sealed class OrganizationMemberRepository(AppDbContext dbContext) : IOrganizationMemberRepository
{
    public async Task<IReadOnlyList<OrganizationMember>> GetAllForCurrentTenantAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.OrganizationMembers
            .AsNoTracking()
            .Include(m => m.User)
            .OrderBy(m => m.JoinedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<OrganizationMember?> GetByIdForCurrentTenantAsync(
        Guid memberId,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers
            .Include(m => m.User)
            .FirstOrDefaultAsync(m => m.Id == memberId, cancellationToken);

    public Task<OrganizationMember?> GetPrimaryByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers
            .IgnoreQueryFilters()
            .Include(m => m.Organization)
            .OrderBy(m => m.JoinedAtUtc)
            .FirstOrDefaultAsync(m => m.UserId == userId, cancellationToken);

    public Task<OrganizationMember?> GetByUserAndOrganizationAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers
            .IgnoreQueryFilters()
            .Include(m => m.Organization)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.OrganizationId == organizationId, cancellationToken);

    public Task<bool> ExistsByEmailInCurrentTenantAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers
            .AsNoTracking()
            .AnyAsync(m => m.User.Email == normalizedEmail, cancellationToken);

    public void Add(OrganizationMember member) => dbContext.OrganizationMembers.Add(member);
}
