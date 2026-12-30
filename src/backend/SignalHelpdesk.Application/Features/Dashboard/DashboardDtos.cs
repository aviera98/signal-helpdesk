namespace SignalHelpdesk.Application.Features.Dashboard;

public sealed record PriorityBreakdownItem(string Priority, int Count);

public sealed record AgentWorkloadItem(Guid AgentId, string AgentName, int ActiveTickets);

public sealed record DashboardSummaryData(
    int TotalTickets,
    int OpenCount,
    int InProgressCount,
    int WaitingOnCustomerCount,
    int ResolvedCount,
    int ClosedCount,
    int SlaOnTrackCount,
    int SlaAtRiskCount,
    int SlaBreachedCount,
    int SlaMetCount,
    double SlaCompliancePercent,
    double AverageResolutionMinutes,
    IReadOnlyList<PriorityBreakdownItem> ByPriority,
    IReadOnlyList<AgentWorkloadItem> AgentWorkload,
    DateTimeOffset ComputedAtUtc);

public sealed record DashboardSummaryDto(
    int TotalTickets,
    int OpenCount,
    int InProgressCount,
    int WaitingOnCustomerCount,
    int ResolvedCount,
    int ClosedCount,
    int SlaOnTrackCount,
    int SlaAtRiskCount,
    int SlaBreachedCount,
    int SlaMetCount,
    double SlaCompliancePercent,
    double AverageResolutionMinutes,
    IReadOnlyList<PriorityBreakdownItem> ByPriority,
    IReadOnlyList<AgentWorkloadItem> AgentWorkload,
    DateTimeOffset ComputedAtUtc,
    bool ServedFromCache)
{
    public static DashboardSummaryDto FromData(DashboardSummaryData data, bool servedFromCache) =>
        new(
            data.TotalTickets,
            data.OpenCount,
            data.InProgressCount,
            data.WaitingOnCustomerCount,
            data.ResolvedCount,
            data.ClosedCount,
            data.SlaOnTrackCount,
            data.SlaAtRiskCount,
            data.SlaBreachedCount,
            data.SlaMetCount,
            data.SlaCompliancePercent,
            data.AverageResolutionMinutes,
            data.ByPriority,
            data.AgentWorkload,
            data.ComputedAtUtc,
            servedFromCache);
}
