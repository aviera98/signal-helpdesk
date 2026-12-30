using System.Text.RegularExpressions;
using SignalHelpdesk.Domain.Events;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed partial class Organization : Entity<Guid>
{
    private Organization() : base(Guid.Empty)
    {
    }

    private Organization(Guid id, string name, string slug, DateTimeOffset createdAtUtc)
        : base(id)
    {
        Name = name;
        Slug = slug;
        NextTicketSequence = 1001;
        CreatedAtUtc = createdAtUtc;
    }

    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public int NextTicketSequence { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public ICollection<OrganizationMember> Members { get; private set; } = [];

    public static Organization Create(string name, string? customSlug = null, DateTimeOffset? utcNow = null)
    {
        var trimmedName = name.Trim();
        var slug = NormalizeSlug(string.IsNullOrWhiteSpace(customSlug) ? trimmedName : customSlug);
        var now = utcNow ?? DateTimeOffset.UtcNow;

        var organization = new Organization(Guid.NewGuid(), trimmedName, slug, now);
        organization.Raise(new OrganizationCreatedDomainEvent(organization.Id, organization.Name, organization.Slug, now));
        return organization;
    }

    public int ConsumeNextTicketSequence() => NextTicketSequence++;

    public static string NormalizeSlug(string raw)
    {
        var lower = raw.Trim().ToLowerInvariant();
        var slug = NonAlphanumericRegex().Replace(lower, "-");
        slug = MultipleHyphensRegex().Replace(slug, "-").Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? $"org-{Guid.NewGuid():N}"[..12] : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultipleHyphensRegex();
}
