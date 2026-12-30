using SignalHelpdesk.Application.Abstractions.Localization;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Domain.Localization;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.System.GetSystemStatus;

internal sealed class GetSystemStatusQueryHandler(
    ICurrentCultureProvider cultureProvider)
    : IQueryHandler<GetSystemStatusQuery, SystemStatusDto>
{
    public Task<Result<SystemStatusDto>> HandleAsync(
        GetSystemStatusQuery query,
        CancellationToken cancellationToken = default)
    {
        var dto = new SystemStatusDto(
            Service: "Signal Helpdesk API",
            Version: "0.1.0-stage0",
            Environment: query.EnvironmentName,
            ArchitecturePattern: "Clean Architecture + Custom CQRS (Zero-Mediator)",
            ActiveLocale: cultureProvider.CurrentLocale,
            SupportedLocales: SupportedLocales.All,
            TimestampUtc: DateTimeOffset.UtcNow);

        return Task.FromResult(Result.Success(dto));
    }
}
