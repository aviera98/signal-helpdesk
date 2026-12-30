using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Abstractions.Persistence;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllForCurrentTenantAsync(CancellationToken cancellationToken = default);
    Task<Category?> GetByIdForCurrentTenantAsync(Guid categoryId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameInCurrentTenantAsync(string name, CancellationToken cancellationToken = default);
    void Add(Category category);
}
