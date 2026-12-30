using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class Category : Entity<Guid>, ITenantEntity
{
    private Category() : base(Guid.Empty)
    {
    }

    private Category(Guid id, Guid organizationId, string name, string colorHex, DateTimeOffset createdAtUtc)
        : base(id)
    {
        OrganizationId = organizationId;
        Name = name;
        ColorHex = colorHex;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string ColorHex { get; private set; } = "#6366f1";
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Category Create(
        Guid organizationId,
        string name,
        string? colorHex = null,
        DateTimeOffset? utcNow = null) =>
        new(
            Guid.NewGuid(),
            organizationId,
            name.Trim(),
            string.IsNullOrWhiteSpace(colorHex) ? "#6366f1" : colorHex.Trim(),
            utcNow ?? DateTimeOffset.UtcNow);
}
