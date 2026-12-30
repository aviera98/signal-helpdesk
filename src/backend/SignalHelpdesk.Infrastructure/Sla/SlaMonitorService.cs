using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SignalHelpdesk.Application.Abstractions.Sla;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Infrastructure.Persistence;

namespace SignalHelpdesk.Infrastructure.Sla;

internal sealed class SlaMonitorService(
    IServiceScopeFactory scopeFactory,
    ILogger<SlaMonitorService> logger)
    : ISlaMonitorService
{
    public async Task<int> EvaluateActiveTicketsAsync(
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        List<Guid> organizationIds;
        await using (var discoveryScope = scopeFactory.CreateAsyncScope())
        {
            var discoveryDb = discoveryScope.ServiceProvider.GetRequiredService<AppDbContext>();
            organizationIds = await discoveryDb.Tickets
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(t =>
                    t.Status != TicketStatus.Resolved &&
                    t.Status != TicketStatus.Closed &&
                    t.SlaStatus != SlaStatus.Breached)
                .Select(t => t.OrganizationId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        var transitionedCount = 0;

        foreach (var orgId in organizationIds)
        {
            await using var orgScope = scopeFactory.CreateAsyncScope();
            var tenantContext = orgScope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext.SetTenant(orgId);

            var dbContext = orgScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var activeTickets = await dbContext.Tickets
                .Where(t =>
                    t.Status != TicketStatus.Resolved &&
                    t.Status != TicketStatus.Closed &&
                    t.SlaStatus != SlaStatus.Breached)
                .ToListAsync(cancellationToken);

            var changedInOrg = 0;
            foreach (var ticket in activeTickets)
            {
                var (changed, previous, next) = ticket.EvaluateSla(utcNow);
                if (!changed)
                {
                    continue;
                }

                changedInOrg++;
                transitionedCount++;

                if (next is SlaStatus.AtRisk or SlaStatus.Breached)
                {
                    var activityType = next == SlaStatus.Breached
                        ? TicketActivityType.SlaBreached
                        : TicketActivityType.SlaAtRisk;

                    dbContext.TicketActivities.Add(TicketActivity.Create(
                        orgId,
                        ticket.Id,
                        actorId: null, // System SLA Worker
                        activityType,
                        JsonSerializer.Serialize(new { from = previous.ToString(), to = next.ToString() }),
                        utcNow));
                }
            }

            if (changedInOrg > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                logger.LogInformation(
                    "SLA monitor updated {Count} ticket(s) for organization {OrganizationId}",
                    changedInOrg,
                    orgId);
            }
        }

        return transitionedCount;
    }
}
