using SignalHelpdesk.Domain.Events;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class TicketComment : Entity<Guid>, ITenantEntity
{
    private TicketComment() : base(Guid.Empty)
    {
    }

    private TicketComment(
        Guid id,
        Guid organizationId,
        Guid ticketId,
        Guid authorId,
        string body,
        bool isInternal,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        OrganizationId = organizationId;
        TicketId = ticketId;
        AuthorId = authorId;
        Body = body;
        IsInternal = isInternal;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid OrganizationId { get; private set; }
    public Guid TicketId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public bool IsInternal { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Ticket Ticket { get; private set; } = null!;
    public User Author { get; private set; } = null!;

    public static TicketComment Create(
        Guid organizationId,
        Guid ticketId,
        Guid authorId,
        string body,
        bool isInternal,
        DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        var comment = new TicketComment(
            Guid.NewGuid(),
            organizationId,
            ticketId,
            authorId,
            body.Trim(),
            isInternal,
            now);

        comment.Raise(new TicketCommentAddedDomainEvent(
            organizationId,
            ticketId,
            comment.Id,
            authorId,
            isInternal,
            now));

        return comment;
    }
}
