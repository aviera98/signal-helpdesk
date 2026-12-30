namespace SignalHelpdesk.Domain.Enums;

public enum TicketStatus
{
    Open = 0,
    InProgress = 1,
    WaitingOnCustomer = 2,
    Resolved = 3,
    Closed = 4
}

public enum TicketPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum SlaStatus
{
    OnTrack = 0,
    AtRisk = 1,
    Breached = 2,
    Met = 3
}

public enum TicketActivityType
{
    Created = 0,
    StatusChanged = 1,
    PriorityChanged = 2,
    Assigned = 3,
    Unassigned = 4,
    CommentAdded = 5,
    InternalNoteAdded = 6,
    SlaAtRisk = 7,
    SlaBreached = 8
}
