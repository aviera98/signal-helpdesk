using Microsoft.EntityFrameworkCore;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(AppDbContext dbContext) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetAllForCurrentTenantAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<Category?> GetByIdForCurrentTenantAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default) =>
        dbContext.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken);

    public Task<bool> ExistsByNameInCurrentTenantAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var lowered = name.Trim().ToLowerInvariant();
        return dbContext.Categories
            .AsNoTracking()
            .AnyAsync(c => c.Name.ToLower() == lowered, cancellationToken);
    }

    public void Add(Category category) => dbContext.Categories.Add(category);
}
