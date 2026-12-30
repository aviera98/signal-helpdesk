using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Events;

public sealed record TicketCreatedDomainEvent(
    Guid OrganizationId,
    Guid TicketId,
    string Code,
    string Title,
    TicketPriority Priority,
    Guid RequesterId,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;

public sealed record TicketStatusChangedDomainEvent(
    Guid OrganizationId,
    Guid TicketId,
    string Code,
    TicketStatus PreviousStatus,
    TicketStatus NewStatus,
    Guid ActorId,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;

public sealed record TicketAssignedDomainEvent(
    Guid OrganizationId,
    Guid TicketId,
    string Code,
    Guid? AssignedAgentId,
    Guid ActorId,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;

public sealed record TicketCommentAddedDomainEvent(
    Guid OrganizationId,
    Guid TicketId,
    Guid CommentId,
    Guid AuthorId,
    bool IsInternal,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;

public sealed record TicketSlaStatusChangedDomainEvent(
    Guid OrganizationId,
    Guid TicketId,
    string Code,
    SlaStatus PreviousStatus,
    SlaStatus NewStatus,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
