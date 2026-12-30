using SignalHelpdesk.Application.Abstractions.Messaging;

namespace SignalHelpdesk.Application.Features.System.GetSystemStatus;

public sealed record GetSystemStatusQuery(string EnvironmentName) : IQuery<SystemStatusDto>;

public sealed record SystemStatusDto(
    string Service,
    string Version,
    string Environment,
    string ArchitecturePattern,
    string ActiveLocale,
    IReadOnlyList<string> SupportedLocales,
    DateTimeOffset TimestampUtc);
