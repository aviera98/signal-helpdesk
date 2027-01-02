using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SignalHelpdesk.Application.Abstractions.Sla;

namespace SignalHelpdesk.Infrastructure.Sla;

/// <summary>
/// Long-running hosted worker that invokes <see cref="ISlaMonitorService"/> every 60 seconds
/// using <see cref="PeriodicTimer"/>. Disabled in the <c>Testing</c> environment so integration tests
/// can trigger SLA evaluation deterministically on demand.
/// </summary>
internal sealed class SlaMonitorBackgroundService(
    ISlaMonitorService slaMonitorService,
    IHostEnvironment environment,
    ILogger<SlaMonitorBackgroundService> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (environment.IsEnvironment("Testing"))
        {
            return;
        }

        using var timer = new PeriodicTimer(Interval);
        logger.LogInformation("SLA Monitor BackgroundService started (interval: {IntervalSeconds}s)", Interval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await slaMonitorService.EvaluateActiveTicketsAsync(DateTimeOffset.UtcNow, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred while running periodic SLA evaluation");
            }
        }
    }
}
