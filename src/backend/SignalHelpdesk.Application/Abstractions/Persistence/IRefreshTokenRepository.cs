using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Abstractions.Persistence;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task RevokeAllActiveForUserAsync(Guid userId, DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    void Add(RefreshToken refreshToken);
}
