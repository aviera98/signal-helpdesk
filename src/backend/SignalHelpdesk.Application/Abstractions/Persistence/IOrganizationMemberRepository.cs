using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Abstractions.Persistence;

public interface IOrganizationMemberRepository
{
    Task<IReadOnlyList<OrganizationMember>> GetAllForCurrentTenantAsync(CancellationToken cancellationToken = default);
    Task<OrganizationMember?> GetByIdForCurrentTenantAsync(Guid memberId, CancellationToken cancellationToken = default);
    Task<OrganizationMember?> GetPrimaryByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<OrganizationMember?> GetByUserAndOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailInCurrentTenantAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    void Add(OrganizationMember member);
}
