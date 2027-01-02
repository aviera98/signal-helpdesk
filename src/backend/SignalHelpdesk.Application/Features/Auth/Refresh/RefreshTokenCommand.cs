using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Auth.Refresh;

public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<AuthResponse>;

internal sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithErrorCode("Auth.RefreshTokenRequired");
    }
}

/// <summary>
/// Rotates a valid refresh token into a new access + refresh token pair.
/// Refresh tokens are stored strictly as SHA-256 hashes; presenting a previously revoked token triggers
/// reuse detection and immediately revokes every active refresh token for that user.
/// </summary>
internal sealed class RefreshTokenCommandHandler(
    IRefreshTokenRepository refreshTokenRepository,
    IUserRepository userRepository,
    IOrganizationMemberRepository memberRepository,
    ITokenProvider tokenProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefreshTokenCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> HandleAsync(
        RefreshTokenCommand command,
        CancellationToken cancellationToken = default)
    {
        var utcNow = DateTimeOffset.UtcNow;
        var tokenHash = tokenProvider.HashRefreshToken(command.RefreshToken);
        var existingToken = await refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return Result.Failure<AuthResponse>(AuthErrors.InvalidRefreshToken);
        }

        // Reuse detection: a previously rotated/revoked token presented again indicates potential token theft.
        // Immediately invalidate all active sessions for the user to force fresh authentication.
        if (existingToken.IsRevoked)
        {
            await refreshTokenRepository.RevokeAllActiveForUserAsync(existingToken.UserId, utcNow, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure<AuthResponse>(AuthErrors.RefreshTokenReuseDetected);
        }

        if (existingToken.IsExpired(utcNow))
        {
            return Result.Failure<AuthResponse>(AuthErrors.InvalidRefreshToken);
        }

        var user = await userRepository.GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return Result.Failure<AuthResponse>(AuthErrors.UserInactive);
        }

        var membership = await memberRepository.GetByUserAndOrganizationAsync(
            user.Id,
            existingToken.OrganizationId,
            cancellationToken);

        if (membership is null)
        {
            return Result.Failure<AuthResponse>(AuthErrors.MembershipNotFound);
        }

        var newRawRefreshToken = tokenProvider.GenerateRefreshToken();
        var newRefreshTokenHash = tokenProvider.HashRefreshToken(newRawRefreshToken);

        existingToken.Revoke(utcNow, newRefreshTokenHash);
        refreshTokenRepository.Add(RefreshToken.Create(
            user.Id,
            membership.OrganizationId,
            newRefreshTokenHash,
            tokenProvider.GetRefreshTokenExpirationUtc(utcNow),
            utcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = tokenProvider.GenerateAccessToken(user, membership, membership.Organization);
        var response = new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            newRawRefreshToken,
            new AuthenticatedUserDto(
                user.Id,
                user.Email,
                user.FullName,
                membership.Role,
                new OrganizationSummaryDto(
                    membership.Organization.Id,
                    membership.Organization.Name,
                    membership.Organization.Slug)));

        return Result.Success(response);
    }
}
