using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class Notification : Entity<Guid>, ITenantEntity
{
    private Notification() : base(Guid.Empty)
    {
    }

    private Notification(
        Guid id,
        Guid organizationId,
        Guid recipientUserId,
        Guid? ticketId,
        string type,
        string title,
        string message,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        OrganizationId = organizationId;
        RecipientUserId = recipientUserId;
        TicketId = ticketId;
        Type = type;
        Title = title;
        Message = message;
        IsRead = false;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid OrganizationId { get; private set; }
    public Guid RecipientUserId { get; private set; }
    public Guid? TicketId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Notification Create(
        Guid organizationId,
        Guid recipientUserId,
        Guid? ticketId,
        string type,
        string title,
        string message,
        DateTimeOffset? utcNow = null) =>
        new(
            Guid.NewGuid(),
            organizationId,
            recipientUserId,
            ticketId,
            type,
            title.Trim(),
            message.Trim(),
            utcNow ?? DateTimeOffset.UtcNow);

    public void MarkAsRead() => IsRead = true;
}
