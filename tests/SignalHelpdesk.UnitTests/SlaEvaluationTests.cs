using FluentAssertions;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Events;
using Xunit;

namespace SignalHelpdesk.UnitTests;

public sealed class SlaEvaluationTests
{
    [Fact]
    public void EvaluateSla_ShouldTransitionFromOnTrackToAtRiskAndBreached()
    {
        var orgId = Guid.NewGuid();
        var createdAt = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
        var policy = SlaPolicy.Create(orgId, TicketPriority.Critical, 20, 120, 75, createdAt);

        var ticket = Ticket.Create(
            orgId,
            1001,
            "Database failover alert",
            "Primary DB failover triggered.",
            TicketPriority.Critical,
            null,
            Guid.NewGuid(),
            createdAt);
        ticket.ApplySlaPolicy(policy, createdAt);
        ticket.ClearDomainEvents();

        // At +10 min (50% of 20 min first response target) -> still OnTrack
        var check1 = ticket.EvaluateSla(createdAt.AddMinutes(10));
        check1.Changed.Should().BeFalse();
        ticket.SlaStatus.Should().Be(SlaStatus.OnTrack);

        // At +16 min (80% >= 75% threshold) -> transitions to AtRisk
        var check2 = ticket.EvaluateSla(createdAt.AddMinutes(16));
        check2.Changed.Should().BeTrue();
        ticket.SlaStatus.Should().Be(SlaStatus.AtRisk);
        ticket.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TicketSlaStatusChangedDomainEvent>();

        ticket.ClearDomainEvents();

        // At +21 min (past 20 min first response target) -> transitions to Breached
        var check3 = ticket.EvaluateSla(createdAt.AddMinutes(21));
        check3.Changed.Should().BeTrue();
        ticket.SlaStatus.Should().Be(SlaStatus.Breached);
        ticket.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TicketSlaStatusChangedDomainEvent>();
    }

    [Fact]
    public void EvaluateSla_WhenResolvedOnTime_ShouldMarkAsMet()
    {
        var orgId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var createdAt = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
        var policy = SlaPolicy.Create(orgId, TicketPriority.High, 60, 480, 80, createdAt);

        var ticket = Ticket.Create(
            orgId,
            1002,
            "Payment retry latency",
            "Latency increased on EU gateway.",
            TicketPriority.High,
            null,
            Guid.NewGuid(),
            createdAt);
        ticket.ApplySlaPolicy(policy, createdAt);

        ticket.RecordPublicReply(authorIsStaff: true, staffId, createdAt.AddMinutes(15));
        ticket.ChangeStatus(TicketStatus.Resolved, staffId, isStaff: true, createdAt.AddMinutes(90)).IsSuccess.Should().BeTrue();

        ticket.SlaStatus.Should().Be(SlaStatus.Met);
    }
}
