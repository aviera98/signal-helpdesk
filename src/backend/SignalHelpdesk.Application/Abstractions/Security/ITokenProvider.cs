using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Abstractions.Security;

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAtUtc);

public interface ITokenProvider
{
    AccessTokenResult GenerateAccessToken(User user, OrganizationMember membership, Organization organization);
    string GenerateRefreshToken();
    string HashRefreshToken(string rawRefreshToken);
    DateTimeOffset GetRefreshTokenExpirationUtc(DateTimeOffset utcNow);
}
