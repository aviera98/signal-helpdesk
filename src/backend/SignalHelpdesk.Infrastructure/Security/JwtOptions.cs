namespace SignalHelpdesk.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "SignalHelpdesk";
    public string Audience { get; init; } = "SignalHelpdesk.Clients";
    public string SecretKey { get; init; } = "SignalHelpdesk-LocalDev-Only-Change-In-Production-Min-32-Chars!";
    public int AccessTokenExpirationMinutes { get; init; } = 15;
    public int RefreshTokenExpirationDays { get; init; } = 7;
}
