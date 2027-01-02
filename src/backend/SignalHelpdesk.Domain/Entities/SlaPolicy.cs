using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

/// <summary>
/// Per-organization SLA target configuration mapped to a <see cref="TicketPriority"/>.
/// Defines first-response and resolution windows (in minutes) plus the percentage threshold
/// at which active tickets transition to <see cref="Enums.SlaStatus.AtRisk"/>.
/// </summary>
public sealed class SlaPolicy : Entity<Guid>, ITenantEntity
{
    private SlaPolicy() : base(Guid.Empty)
    {
    }

    private SlaPolicy(
        Guid id,
        Guid organizationId,
        TicketPriority priority,
        int firstResponseTargetMinutes,
        int resolutionTargetMinutes,
        int atRiskThresholdPercent,
        DateTimeOffset updatedAtUtc)
        : base(id)
    {
        OrganizationId = organizationId;
        Priority = priority;
        FirstResponseTargetMinutes = firstResponseTargetMinutes;
        ResolutionTargetMinutes = resolutionTargetMinutes;
        AtRiskThresholdPercent = atRiskThresholdPercent;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid OrganizationId { get; private set; }
    public TicketPriority Priority { get; private set; }
    public int FirstResponseTargetMinutes { get; private set; }
    public int ResolutionTargetMinutes { get; private set; }
    public int AtRiskThresholdPercent { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static SlaPolicy Create(
        Guid organizationId,
        TicketPriority priority,
        int firstResponseTargetMinutes,
        int resolutionTargetMinutes,
        int atRiskThresholdPercent,
        DateTimeOffset? utcNow = null) =>
        new(
            Guid.NewGuid(),
            organizationId,
            priority,
            firstResponseTargetMinutes,
            resolutionTargetMinutes,
            atRiskThresholdPercent,
            utcNow ?? DateTimeOffset.UtcNow);

    public static IReadOnlyList<SlaPolicy> CreateDefaults(Guid organizationId, DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        return
        [
            Create(organizationId, TicketPriority.Critical, 15, 120, 75, now),
            Create(organizationId, TicketPriority.High, 60, 480, 80, now),
            Create(organizationId, TicketPriority.Medium, 240, 1440, 80, now),
            Create(organizationId, TicketPriority.Low, 480, 4320, 85, now)
        ];
    }

    public void UpdateTargets(
        int firstResponseTargetMinutes,
        int resolutionTargetMinutes,
        int atRiskThresholdPercent,
        DateTimeOffset? utcNow = null)
    {
        FirstResponseTargetMinutes = firstResponseTargetMinutes;
        ResolutionTargetMinutes = resolutionTargetMinutes;
        AtRiskThresholdPercent = atRiskThresholdPercent;
        UpdatedAtUtc = utcNow ?? DateTimeOffset.UtcNow;
    }
}
