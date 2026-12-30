using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class RefreshToken : Entity<Guid>
{
    private RefreshToken() : base(Guid.Empty)
    {
    }

    private RefreshToken(
        Guid id,
        Guid userId,
        Guid organizationId,
        string tokenHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
        : base(id)
    {
        UserId = userId;
        OrganizationId = organizationId;
        TokenHash = tokenHash;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid UserId { get; private set; }
    public Guid OrganizationId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public User User { get; private set; } = null!;

    public bool IsRevoked => RevokedAtUtc.HasValue;

    public bool IsExpired(DateTimeOffset utcNow) => utcNow >= ExpiresAtUtc;

    public bool IsActive(DateTimeOffset utcNow) => !IsRevoked && !IsExpired(utcNow);

    public static RefreshToken Create(
        Guid userId,
        Guid organizationId,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset? utcNow = null) =>
        new(
            Guid.NewGuid(),
            userId,
            organizationId,
            tokenHash,
            utcNow ?? DateTimeOffset.UtcNow,
            expiresAtUtc);

    public void Revoke(DateTimeOffset utcNow, string? replacedByTokenHash = null)
    {
        RevokedAtUtc = utcNow;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
