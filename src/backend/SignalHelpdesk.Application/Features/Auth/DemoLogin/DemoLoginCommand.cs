using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Demo;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Behaviors;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Auth.DemoLogin;

public sealed record DemoLoginCommand(string Role) : ICommand<AuthResponse>;

internal sealed class DemoLoginCommandValidator : AbstractValidator<DemoLoginCommand>
{
    private static readonly string[] AllowedDemoRoles = [SystemRoles.Owner, SystemRoles.Agent, SystemRoles.Requester];

    public DemoLoginCommandValidator()
    {
        RuleFor(x => x.Role)
            .Must(role => AllowedDemoRoles.Contains(role, StringComparer.Ordinal))
            .WithErrorCode("Demo.InvalidRole")
            .WithMessage("Demo role must be Owner, Agent, or Requester.");
    }
}

internal sealed class DemoLoginCommandHandler(
    IDemoDataSeeder demoDataSeeder,
    IOrganizationMemberRepository memberRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ITokenProvider tokenProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DemoLoginCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> HandleAsync(
        DemoLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!demoDataSeeder.IsEnabled)
        {
            return Result.Failure<AuthResponse>(
                Error.Forbidden("Demo.Disabled", "Interactive demo mode is disabled in this environment."));
        }

        var seed = await demoDataSeeder.EnsureSeededAsync(cancellationToken);

        var targetUser = command.Role switch
        {
            SystemRoles.Owner => seed.Owner,
            SystemRoles.Agent => seed.Agent,
            _ => seed.Requester
        };

        var membership = await memberRepository.GetByUserAndOrganizationAsync(
            targetUser.Id,
            seed.Organization.Id,
            cancellationToken);

        if (membership is null)
        {
            return Result.Failure<AuthResponse>(AuthErrors.MembershipNotFound);
        }

        var utcNow = DateTimeOffset.UtcNow;
        var rawRefreshToken = tokenProvider.GenerateRefreshToken();
        var refreshTokenHash = tokenProvider.HashRefreshToken(rawRefreshToken);

        refreshTokenRepository.Add(RefreshToken.Create(
            targetUser.Id,
            seed.Organization.Id,
            refreshTokenHash,
            tokenProvider.GetRefreshTokenExpirationUtc(utcNow),
            utcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        ApplicationTelemetry.LoginsCounter.Add(1, new KeyValuePair<string, object?>("method", "demo"));

        var accessToken = tokenProvider.GenerateAccessToken(targetUser, membership, seed.Organization);
        return Result.Success(new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            rawRefreshToken,
            new AuthenticatedUserDto(
                targetUser.Id,
                targetUser.Email,
                targetUser.FullName,
                membership.Role,
                new OrganizationSummaryDto(
                    seed.Organization.Id,
                    seed.Organization.Name,
                    seed.Organization.Slug))));
    }
}
