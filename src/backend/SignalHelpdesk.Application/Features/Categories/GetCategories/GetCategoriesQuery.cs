using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Categories.GetCategories;

public sealed record GetCategoriesQuery : IQuery<IReadOnlyList<CategoryDto>>;

internal sealed class GetCategoriesQueryHandler(
    ITenantContext tenantContext,
    ICategoryRepository categoryRepository)
    : IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public async Task<Result<IReadOnlyList<CategoryDto>>> HandleAsync(
        GetCategoriesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved)
        {
            return Result.Failure<IReadOnlyList<CategoryDto>>(OrganizationErrors.TenantNotResolved);
        }

        var categories = await categoryRepository.GetAllForCurrentTenantAsync(cancellationToken);
        IReadOnlyList<CategoryDto> dtos = categories
            .Select(c => new CategoryDto(c.Id, c.Name, c.ColorHex, c.CreatedAtUtc))
            .ToArray();

        return Result.Success(dtos);
    }
}
