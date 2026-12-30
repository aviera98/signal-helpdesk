using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Events;

public sealed record OrganizationCreatedDomainEvent(
    Guid OrganizationId,
    string Name,
    string Slug,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
