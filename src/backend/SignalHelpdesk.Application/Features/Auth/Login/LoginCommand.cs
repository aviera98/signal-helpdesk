using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Behaviors;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Auth.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<AuthResponse>;

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithErrorCode("Auth.EmailRequired")
            .EmailAddress().WithErrorCode("Auth.EmailInvalid");

        RuleFor(x => x.Password)
            .NotEmpty().WithErrorCode("Auth.PasswordRequired");
    }
}

internal sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IOrganizationMemberRepository memberRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordHasher passwordHasher,
    ITokenProvider tokenProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<LoginCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = User.NormalizeEmail(command.Email);
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            return Result.Failure<AuthResponse>(AuthErrors.InvalidCredentials);
        }

        if (!user.IsActive)
        {
            return Result.Failure<AuthResponse>(AuthErrors.UserInactive);
        }

        var membership = await memberRepository.GetPrimaryByUserIdAsync(user.Id, cancellationToken);
        if (membership is null)
        {
            return Result.Failure<AuthResponse>(AuthErrors.MembershipNotFound);
        }

        var utcNow = DateTimeOffset.UtcNow;
        var rawRefreshToken = tokenProvider.GenerateRefreshToken();
        var refreshTokenHash = tokenProvider.HashRefreshToken(rawRefreshToken);

        refreshTokenRepository.Add(RefreshToken.Create(
            user.Id,
            membership.OrganizationId,
            refreshTokenHash,
            tokenProvider.GetRefreshTokenExpirationUtc(utcNow),
            utcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        ApplicationTelemetry.LoginsCounter.Add(1, new KeyValuePair<string, object?>("method", "password"));

        var accessToken = tokenProvider.GenerateAccessToken(user, membership, membership.Organization);
        var response = new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            rawRefreshToken,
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
