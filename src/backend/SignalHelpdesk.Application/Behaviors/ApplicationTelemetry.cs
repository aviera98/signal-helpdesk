using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SignalHelpdesk.Application.Behaviors;

public static class ApplicationTelemetry
{
    public const string ActivitySourceName = "SignalHelpdesk.Application";
    public const string MeterName = "SignalHelpdesk.Application";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
    public static readonly Meter Meter = new(MeterName, "1.0.0");

    public static readonly Counter<long> TicketsCreatedCounter = Meter.CreateCounter<long>(
        "signal_helpdesk.tickets.created",
        unit: "{ticket}",
        description: "Total number of tickets created across organizations.");

    public static readonly Counter<long> SlaAlertsCounter = Meter.CreateCounter<long>(
        "signal_helpdesk.sla.alerts",
        unit: "{alert}",
        description: "Total number of SLA AtRisk and Breached alerts emitted.");

    public static readonly Counter<long> LoginsCounter = Meter.CreateCounter<long>(
        "signal_helpdesk.auth.logins",
        unit: "{login}",
        description: "Total successful user authentications by method.");
}
