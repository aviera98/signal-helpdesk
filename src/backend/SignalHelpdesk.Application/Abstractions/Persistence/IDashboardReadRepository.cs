using SignalHelpdesk.Application.Features.Dashboard;

namespace SignalHelpdesk.Application.Abstractions.Persistence;

public interface IDashboardReadRepository
{
    Task<DashboardSummaryData> GetSummaryForCurrentTenantAsync(CancellationToken cancellationToken = default);
}
