using SignalHelpdesk.Application.Abstractions.Caching;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Dashboard.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery : IQuery<DashboardSummaryDto>;

internal sealed class GetDashboardSummaryQueryHandler(
    ITenantContext tenantContext,
    ICacheService cacheService,
    IDashboardReadRepository dashboardReadRepository)
    : IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(2);

    public async Task<Result<DashboardSummaryDto>> HandleAsync(
        GetDashboardSummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.OrganizationId.HasValue)
        {
            return Result.Failure<DashboardSummaryDto>(OrganizationErrors.TenantNotResolved);
        }

        var cacheKey = CacheKeys.DashboardSummary(tenantContext.OrganizationId.Value);
        var cached = await cacheService.GetAsync<DashboardSummaryData>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return Result.Success(DashboardSummaryDto.FromData(cached, servedFromCache: true));
        }

        var fresh = await dashboardReadRepository.GetSummaryForCurrentTenantAsync(cancellationToken);
        await cacheService.SetAsync(cacheKey, fresh, CacheTtl, cancellationToken);

        return Result.Success(DashboardSummaryDto.FromData(fresh, servedFromCache: false));
    }
}
