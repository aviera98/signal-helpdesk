using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Events;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class Ticket : Entity<Guid>, ITenantEntity
{
    private Ticket() : base(Guid.Empty)
    {
    }

    private Ticket(
        Guid id,
        Guid organizationId,
        string code,
        string title,
        string description,
        TicketPriority priority,
        Guid? categoryId,
        Guid requesterId,
        DateTimeOffset utcNow)
        : base(id)
    {
        OrganizationId = organizationId;
        Code = code;
        Title = title;
        Description = description;
        Status = TicketStatus.Open;
        Priority = priority;
        CategoryId = categoryId;
        RequesterId = requesterId;
        CreatedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public Guid OrganizationId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public TicketStatus Status { get; private set; }
    public TicketPriority Priority { get; private set; }
    public Guid? CategoryId { get; private set; }
    public Guid RequesterId { get; private set; }
    public Guid? AssignedAgentId { get; private set; }
    public DateTimeOffset? FirstRespondedAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public Category? Category { get; private set; }
    public User Requester { get; private set; } = null!;
    public User? AssignedAgent { get; private set; }
    public ICollection<TicketComment> Comments { get; private set; } = [];
    public ICollection<TicketActivity> Activities { get; private set; } = [];

    public static Ticket Create(
        Guid organizationId,
        int sequenceNumber,
        string title,
        string description,
        TicketPriority priority,
        Guid? categoryId,
        Guid requesterId,
        DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        var code = $"SIG-{sequenceNumber}";
        var ticket = new Ticket(
            Guid.NewGuid(),
            organizationId,
            code,
            title.Trim(),
            description.Trim(),
            priority,
            categoryId,
            requesterId,
            now);

        ticket.Raise(new TicketCreatedDomainEvent(
            organizationId,
            ticket.Id,
            ticket.Code,
            ticket.Title,
            ticket.Priority,
            requesterId,
            now));

        return ticket;
    }

    public Result ChangeStatus(TicketStatus targetStatus, Guid actorId, bool isStaff, DateTimeOffset? utcNow = null)
    {
        if (Status == targetStatus)
        {
            return Result.Success();
        }

        if (!CanTransition(Status, targetStatus, isStaff))
        {
            return Result.Failure(TicketErrors.InvalidStatusTransition);
        }

        var now = utcNow ?? DateTimeOffset.UtcNow;
        var previousStatus = Status;
        Status = targetStatus;
        UpdatedAtUtc = now;

        switch (targetStatus)
        {
            case TicketStatus.Resolved:
                ResolvedAtUtc = now;
                ClosedAtUtc = null;
                break;
            case TicketStatus.Closed:
                ResolvedAtUtc ??= now;
                ClosedAtUtc = now;
                break;
            case TicketStatus.InProgress:
                if (previousStatus is TicketStatus.Resolved or TicketStatus.Closed)
                {
                    ResolvedAtUtc = null;
                    ClosedAtUtc = null;
                }
                break;
        }

        Raise(new TicketStatusChangedDomainEvent(
            OrganizationId,
            Id,
            Code,
            previousStatus,
            targetStatus,
            actorId,
            now));

        return Result.Success();
    }

    public void Assign(Guid? agentUserId, Guid actorId, DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        AssignedAgentId = agentUserId;
        UpdatedAtUtc = now;

        Raise(new TicketAssignedDomainEvent(OrganizationId, Id, Code, agentUserId, actorId, now));
    }

    public void ChangePriority(TicketPriority newPriority, DateTimeOffset? utcNow = null)
    {
        Priority = newPriority;
        UpdatedAtUtc = utcNow ?? DateTimeOffset.UtcNow;
    }

    public void RecordPublicReply(bool authorIsStaff, Guid actorId, DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        UpdatedAtUtc = now;

        if (authorIsStaff && FirstRespondedAtUtc is null)
        {
            FirstRespondedAtUtc = now;
        }

        // When a requester replies while ticket is waiting on customer, move back to InProgress automatically.
        if (!authorIsStaff && Status == TicketStatus.WaitingOnCustomer)
        {
            var previousStatus = Status;
            Status = TicketStatus.InProgress;
            Raise(new TicketStatusChangedDomainEvent(
                OrganizationId,
                Id,
                Code,
                previousStatus,
                Status,
                actorId,
                now));
        }
    }

    public static bool CanTransition(TicketStatus from, TicketStatus to, bool isStaff)
    {
        if (!isStaff)
        {
            // Requesters can only confirm resolution (Resolved -> Closed) or reopen a resolved ticket (Resolved -> InProgress).
            return from == TicketStatus.Resolved && to is TicketStatus.Closed or TicketStatus.InProgress;
        }

        return from switch
        {
            TicketStatus.Open => to is TicketStatus.InProgress or TicketStatus.WaitingOnCustomer or TicketStatus.Resolved or TicketStatus.Closed,
            TicketStatus.InProgress => to is TicketStatus.WaitingOnCustomer or TicketStatus.Resolved or TicketStatus.Closed,
            TicketStatus.WaitingOnCustomer => to is TicketStatus.InProgress or TicketStatus.Resolved or TicketStatus.Closed,
            TicketStatus.Resolved => to is TicketStatus.InProgress or TicketStatus.Closed,
            TicketStatus.Closed => to is TicketStatus.InProgress,
            _ => false
        };
    }
}
