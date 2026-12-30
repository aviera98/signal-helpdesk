using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Abstractions.Demo;

public sealed record DemoSeedResult(
    Organization Organization,
    User Owner,
    User Agent,
    User Requester);

public interface IDemoDataSeeder
{
    bool IsEnabled { get; }
    Task<DemoSeedResult> EnsureSeededAsync(CancellationToken cancellationToken = default);
}
