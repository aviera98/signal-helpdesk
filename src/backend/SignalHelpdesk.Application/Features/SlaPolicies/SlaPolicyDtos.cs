using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Features.SlaPolicies;

public sealed record SlaPolicyDto(
    Guid Id,
    string Priority,
    int FirstResponseTargetMinutes,
    int ResolutionTargetMinutes,
    int AtRiskThresholdPercent,
    DateTimeOffset UpdatedAtUtc)
{
    public static SlaPolicyDto FromEntity(SlaPolicy policy) =>
        new(
            policy.Id,
            policy.Priority.ToString(),
            policy.FirstResponseTargetMinutes,
            policy.ResolutionTargetMinutes,
            policy.AtRiskThresholdPercent,
            policy.UpdatedAtUtc);
}
