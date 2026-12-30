namespace SignalHelpdesk.Application.Abstractions.Sla;

public interface ISlaMonitorService
{
    Task<int> EvaluateActiveTicketsAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default);
}
