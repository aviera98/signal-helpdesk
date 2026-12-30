namespace SignalHelpdesk.Domain.Primitives;

public interface IDomainEvent
{
    DateTimeOffset OccurredOnUtc { get; }
}
