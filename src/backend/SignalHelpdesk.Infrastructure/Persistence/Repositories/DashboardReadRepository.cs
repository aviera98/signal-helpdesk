using Microsoft.EntityFrameworkCore;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Features.Dashboard;
using SignalHelpdesk.Domain.Enums;

namespace SignalHelpdesk.Infrastructure.Persistence.Repositories;

/// <summary>
/// Read-optimized repository that computes operational KPIs (backlog, SLA compliance, MTTR,
/// priority breakdown, and active agent workload) for the current tenant. Results are cached
/// by <c>GetDashboardSummaryQueryHandler</c> and invalidated immediately by ticket domain events.
/// </summary>
internal sealed class DashboardReadRepository(AppDbContext dbContext) : IDashboardReadRepository
{
    public async Task<DashboardSummaryData> GetSummaryForCurrentTenantAsync(
        CancellationToken cancellationToken = default)
    {
        var tickets = await dbContext.Tickets
            .AsNoTracking()
            .Include(t => t.AssignedAgent)
            .Select(t => new
            {
                t.Status,
                t.Priority,
                t.SlaStatus,
                t.AssignedAgentId,
                AssignedAgentName = t.AssignedAgent != null ? t.AssignedAgent.FullName : null,
                t.CreatedAtUtc,
                t.ResolvedAtUtc
            })
            .ToListAsync(cancellationToken);

        var total = tickets.Count;
        var openCount = tickets.Count(t => t.Status == TicketStatus.Open);
        var inProgressCount = tickets.Count(t => t.Status == TicketStatus.InProgress);
        var waitingCount = tickets.Count(t => t.Status == TicketStatus.WaitingOnCustomer);
        var resolvedCount = tickets.Count(t => t.Status == TicketStatus.Resolved);
        var closedCount = tickets.Count(t => t.Status == TicketStatus.Closed);

        var slaOnTrack = tickets.Count(t => t.SlaStatus == SlaStatus.OnTrack);
        var slaAtRisk = tickets.Count(t => t.SlaStatus == SlaStatus.AtRisk);
        var slaBreached = tickets.Count(t => t.SlaStatus == SlaStatus.Breached);
        var slaMet = tickets.Count(t => t.SlaStatus == SlaStatus.Met);

        var compliancePercent = total == 0
            ? 100.0
            : Math.Round(((total - slaBreached) / (double)total) * 100.0, 1);

        var resolvedDurations = tickets
            .Where(t => t.ResolvedAtUtc.HasValue)
            .Select(t => Math.Max(0, (t.ResolvedAtUtc!.Value - t.CreatedAtUtc).TotalMinutes))
            .ToArray();

        var avgResolutionMinutes = resolvedDurations.Length == 0
            ? 0.0
            : Math.Round(resolvedDurations.Average(), 1);

        var byPriority = Enum.GetValues<TicketPriority>()
            .OrderByDescending(p => p)
            .Select(p => new PriorityBreakdownItem(p.ToString(), tickets.Count(t => t.Priority == p)))
            .ToArray();

        var workload = tickets
            .Where(t =>
                t.AssignedAgentId.HasValue &&
                t.Status is not (TicketStatus.Resolved or TicketStatus.Closed))
            .GroupBy(t => new { Id = t.AssignedAgentId!.Value, Name = t.AssignedAgentName ?? "Agent" })
            .Select(g => new AgentWorkloadItem(g.Key.Id, g.Key.Name, g.Count()))
            .OrderByDescending(w => w.ActiveTickets)
            .ToArray();

        return new DashboardSummaryData(
            total,
            openCount,
            inProgressCount,
            waitingCount,
            resolvedCount,
            closedCount,
            slaOnTrack,
            slaAtRisk,
            slaBreached,
            slaMet,
            compliancePercent,
            avgResolutionMinutes,
            byPriority,
            workload,
            DateTimeOffset.UtcNow);
    }
}
