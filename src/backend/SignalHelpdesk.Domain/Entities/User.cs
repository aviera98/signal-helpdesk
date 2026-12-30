using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class User : Entity<Guid>
{
    private User() : base(Guid.Empty)
    {
    }

    private User(Guid id, string email, string fullName, string passwordHash, DateTimeOffset createdAtUtc)
        : base(id)
    {
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public ICollection<OrganizationMember> Memberships { get; private set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = [];

    public static User Create(string email, string fullName, string passwordHash, DateTimeOffset? utcNow = null) =>
        new(
            Guid.NewGuid(),
            NormalizeEmail(email),
            fullName.Trim(),
            passwordHash,
            utcNow ?? DateTimeOffset.UtcNow);

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
