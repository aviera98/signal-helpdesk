using FluentAssertions;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Events;
using Xunit;

namespace SignalHelpdesk.UnitTests;

public sealed class TicketStateMachineTests
{
    [Fact]
    public void Ticket_Create_ShouldFormatCodeAndRaiseCreatedEvent()
    {
        var orgId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();

        var ticket = Ticket.Create(
            orgId,
            1001,
            "Checkout webhook timeout",
            "Seeing 504 timeouts on Stripe webhook endpoint.",
            TicketPriority.Critical,
            null,
            requesterId);

        ticket.Code.Should().Be("SIG-1001");
        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TicketCreatedDomainEvent>();
    }

    [Fact]
    public void ChangeStatus_RequesterCanOnlyCloseOrReopenResolvedTicket()
    {
        var requesterId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var ticket = Ticket.Create(Guid.NewGuid(), 1001, "Login error", "Cannot sign in.", TicketPriority.High, null, requesterId);

        // Requester cannot move Open -> InProgress directly
        var forbidden = ticket.ChangeStatus(TicketStatus.InProgress, requesterId, isStaff: false);
        forbidden.IsFailure.Should().BeTrue();
        forbidden.Error.Should().Be(TicketErrors.InvalidStatusTransition);

        // Staff moves Open -> Resolved
        ticket.ChangeStatus(TicketStatus.Resolved, staffId, isStaff: true).IsSuccess.Should().BeTrue();
        ticket.ResolvedAtUtc.Should().NotBeNull();

        // Requester reopens Resolved -> InProgress
        ticket.ChangeStatus(TicketStatus.InProgress, requesterId, isStaff: false).IsSuccess.Should().BeTrue();
        ticket.ResolvedAtUtc.Should().BeNull();

        // Staff resolves again -> Requester confirms Closed
        ticket.ChangeStatus(TicketStatus.Resolved, staffId, isStaff: true).IsSuccess.Should().BeTrue();
        ticket.ChangeStatus(TicketStatus.Closed, requesterId, isStaff: false).IsSuccess.Should().BeTrue();
        ticket.ClosedAtUtc.Should().NotBeNull();

        // Requester cannot reopen Closed ticket (Staff only)
        ticket.ChangeStatus(TicketStatus.InProgress, requesterId, isStaff: false).IsFailure.Should().BeTrue();
        ticket.ChangeStatus(TicketStatus.InProgress, staffId, isStaff: true).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void RecordPublicReply_ShouldSealFirstResponseForStaffAndResumeWaitingOnCustomerForRequester()
    {
        var requesterId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var ticket = Ticket.Create(Guid.NewGuid(), 1002, "Billing invoice missing", "Need Q4 invoice PDF.", TicketPriority.Medium, null, requesterId);

        var t1 = DateTimeOffset.UtcNow.AddMinutes(5);
        ticket.RecordPublicReply(authorIsStaff: true, staffId, t1);
        ticket.FirstRespondedAtUtc.Should().Be(t1);

        var t2 = t1.AddMinutes(10);
        ticket.RecordPublicReply(authorIsStaff: true, staffId, t2);
        ticket.FirstRespondedAtUtc.Should().Be(t1); // Sealed on first response

        ticket.ChangeStatus(TicketStatus.WaitingOnCustomer, staffId, isStaff: true).IsSuccess.Should().BeTrue();
        ticket.RecordPublicReply(authorIsStaff: false, requesterId, t2.AddMinutes(2));
        ticket.Status.Should().Be(TicketStatus.InProgress);
    }
}
