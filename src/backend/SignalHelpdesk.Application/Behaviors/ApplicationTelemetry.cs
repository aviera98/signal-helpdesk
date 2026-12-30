using System.Diagnostics;

namespace SignalHelpdesk.Application.Behaviors;

public static class ApplicationTelemetry
{
    public const string ActivitySourceName = "SignalHelpdesk.Application";
    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
}
