using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Organizations.Common;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Organizations.CreateMember;

public sealed record CreateOrganizationMemberCommand(
    string FullName,
    string Email,
    string Password,
    string Role) : ICommand<OrganizationMemberDto>;

internal sealed class CreateOrganizationMemberCommandValidator : AbstractValidator<CreateOrganizationMemberCommand>
{
    private static readonly string[] AssignableRoles = [SystemRoles.Admin, SystemRoles.Agent, SystemRoles.Requester];

    public CreateOrganizationMemberCommandValidator()
    {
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

        RuleFor(x => x.Role)
            .Must(role => AssignableRoles.Contains(role, StringComparer.Ordinal))
            .WithErrorCode("Organization.InvalidRole")
            .WithMessage("Role must be Admin, Agent, or Requester.");
    }
}

internal sealed class CreateOrganizationMemberCommandHandler(
    ITenantContext tenantContext,
    IUserRepository userRepository,
    IOrganizationMemberRepository memberRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateOrganizationMemberCommand, OrganizationMemberDto>
{
    public async Task<Result<OrganizationMemberDto>> HandleAsync(
        CreateOrganizationMemberCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.OrganizationId.HasValue)
        {
            return Result.Failure<OrganizationMemberDto>(OrganizationErrors.TenantNotResolved);
        }

        var normalizedEmail = User.NormalizeEmail(command.Email);
        if (await userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            return Result.Failure<OrganizationMemberDto>(AuthErrors.EmailAlreadyInUse);
        }

        var utcNow = DateTimeOffset.UtcNow;
        var passwordHash = passwordHasher.Hash(command.Password);
        var user = User.Create(normalizedEmail, command.FullName, passwordHash, utcNow);

        var memberResult = OrganizationMember.Create(
            tenantContext.OrganizationId.Value,
            user.Id,
            command.Role,
            utcNow);

        if (memberResult.IsFailure)
        {
            return Result.Failure<OrganizationMemberDto>(memberResult.Error);
        }

        var member = memberResult.Value;
        userRepository.Add(user);
        memberRepository.Add(member);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new OrganizationMemberDto(
            member.Id,
            user.Id,
            user.Email,
            user.FullName,
            member.Role,
            user.IsActive,
            member.JoinedAtUtc));
    }
}
