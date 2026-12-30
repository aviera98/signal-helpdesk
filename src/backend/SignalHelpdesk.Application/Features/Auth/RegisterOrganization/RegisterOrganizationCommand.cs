using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Auth.RegisterOrganization;

public sealed record RegisterOrganizationCommand(
    string OrganizationName,
    string? OrganizationSlug,
    string FullName,
    string Email,
    string Password) : ICommand<AuthResponse>;

internal sealed class RegisterOrganizationCommandValidator : AbstractValidator<RegisterOrganizationCommand>
{
    public RegisterOrganizationCommandValidator()
    {
        RuleFor(x => x.OrganizationName)
            .NotEmpty().WithErrorCode("Organization.NameRequired")
            .MinimumLength(2).WithErrorCode("Organization.NameTooShort")
            .MaximumLength(120).WithErrorCode("Organization.NameTooLong");

        RuleFor(x => x.OrganizationSlug)
            .MaximumLength(80).WithErrorCode("Organization.SlugTooLong")
            .Matches("^[a-zA-Z0-9-]+$").When(x => !string.IsNullOrWhiteSpace(x.OrganizationSlug))
            .WithErrorCode("Organization.SlugInvalidFormat");

        RuleFor(x => x.FullName)
            .NotEmpty().WithErrorCode("Auth.FullNameRequired")
            .MinimumLength(2).WithErrorCode("Auth.FullNameTooShort")
            .MaximumLength(120).WithErrorCode("Auth.FullNameTooLong");

        RuleFor(x => x.Email)
            .NotEmpty().WithErrorCode("Auth.EmailRequired")
            .EmailAddress().WithErrorCode("Auth.EmailInvalid")
            .MaximumLength(256).WithErrorCode("Auth.EmailTooLong");

        RuleFor(x => x.Password)
            .NotEmpty().WithErrorCode("Auth.PasswordRequired")
            .MinimumLength(8).WithErrorCode("Auth.PasswordTooShort")
            .Matches("[A-Z]").WithErrorCode("Auth.PasswordMissingUppercase")
            .Matches("[a-z]").WithErrorCode("Auth.PasswordMissingLowercase")
            .Matches("[0-9]").WithErrorCode("Auth.PasswordMissingDigit");
    }
}

internal sealed class RegisterOrganizationCommandHandler(
    IOrganizationRepository organizationRepository,
    IUserRepository userRepository,
    IOrganizationMemberRepository memberRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ICategoryRepository categoryRepository,
    ISlaPolicyRepository slaPolicyRepository,
    IPasswordHasher passwordHasher,
    ITokenProvider tokenProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RegisterOrganizationCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> HandleAsync(
        RegisterOrganizationCommand command,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = User.NormalizeEmail(command.Email);
        if (await userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            return Result.Failure<AuthResponse>(AuthErrors.EmailAlreadyInUse);
        }

        var desiredSlug = Organization.NormalizeSlug(
            string.IsNullOrWhiteSpace(command.OrganizationSlug)
                ? command.OrganizationName
                : command.OrganizationSlug);

        if (await organizationRepository.ExistsBySlugAsync(desiredSlug, cancellationToken))
        {
            return Result.Failure<AuthResponse>(OrganizationErrors.SlugAlreadyInUse);
        }

        var utcNow = DateTimeOffset.UtcNow;
        var organization = Organization.Create(command.OrganizationName, desiredSlug, utcNow);
        var passwordHash = passwordHasher.Hash(command.Password);
        var user = User.Create(normalizedEmail, command.FullName, passwordHash, utcNow);

        var membershipResult = OrganizationMember.Create(organization.Id, user.Id, SystemRoles.Owner, utcNow);
        if (membershipResult.IsFailure)
        {
            return Result.Failure<AuthResponse>(membershipResult.Error);
        }

        var membership = membershipResult.Value;

        var rawRefreshToken = tokenProvider.GenerateRefreshToken();
        var refreshTokenHash = tokenProvider.HashRefreshToken(rawRefreshToken);
        var refreshToken = RefreshToken.Create(
            user.Id,
            organization.Id,
            refreshTokenHash,
            tokenProvider.GetRefreshTokenExpirationUtc(utcNow),
            utcNow);

        organizationRepository.Add(organization);
        userRepository.Add(user);
        memberRepository.Add(membership);
        refreshTokenRepository.Add(refreshToken);

        // Seed starter categories and default SLA policies for the new organization workspace.
        categoryRepository.Add(Category.Create(organization.Id, "General Support", "#6366f1", utcNow));
        categoryRepository.Add(Category.Create(organization.Id, "Technical Incident", "#ef4444", utcNow));
        categoryRepository.Add(Category.Create(organization.Id, "Billing & Account", "#10b981", utcNow));
        slaPolicyRepository.AddRange(SlaPolicy.CreateDefaults(organization.Id, utcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = tokenProvider.GenerateAccessToken(user, membership, organization);
        var response = new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            rawRefreshToken,
            new AuthenticatedUserDto(
                user.Id,
                user.Email,
                user.FullName,
                membership.Role,
                new OrganizationSummaryDto(organization.Id, organization.Name, organization.Slug)));

        return Result.Success(response);
    }
}
