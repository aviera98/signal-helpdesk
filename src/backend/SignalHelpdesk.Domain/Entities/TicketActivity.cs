using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class TicketActivity : Entity<Guid>, ITenantEntity
{
    private TicketActivity() : base(Guid.Empty)
    {
    }

    private TicketActivity(
        Guid id,
        Guid organizationId,
        Guid ticketId,
        Guid? actorId,
        TicketActivityType activityType,
        string metadataJson,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        OrganizationId = organizationId;
        TicketId = ticketId;
        ActorId = actorId;
        ActivityType = activityType;
        MetadataJson = metadataJson;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid OrganizationId { get; private set; }
    public Guid TicketId { get; private set; }
    public Guid? ActorId { get; private set; }
    public TicketActivityType ActivityType { get; private set; }
    public string MetadataJson { get; private set; } = "{}";
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Ticket Ticket { get; private set; } = null!;
    public User? Actor { get; private set; }

    public static TicketActivity Create(
        Guid organizationId,
        Guid ticketId,
        Guid? actorId,
        TicketActivityType activityType,
        string metadataJson = "{}",
        DateTimeOffset? utcNow = null) =>
        new(
            Guid.NewGuid(),
            organizationId,
            ticketId,
            actorId,
            activityType,
            metadataJson,
            utcNow ?? DateTimeOffset.UtcNow);
}
