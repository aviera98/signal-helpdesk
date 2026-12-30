using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Auth.Logout;

public sealed record LogoutCommand(string RefreshToken) : ICommand;

internal sealed class LogoutCommandHandler(
    IRefreshTokenRepository refreshTokenRepository,
    ITokenProvider tokenProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<LogoutCommand>
{
    public async Task<Result> HandleAsync(
        LogoutCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return Result.Success();
        }

        var tokenHash = tokenProvider.HashRefreshToken(command.RefreshToken);
        var existingToken = await refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (existingToken is not null && !existingToken.IsRevoked)
        {
            existingToken.Revoke(DateTimeOffset.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
