using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Organizations.Common;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Organizations.UpdateMemberRole;

public sealed record UpdateOrganizationMemberRoleCommand(
    Guid MemberId,
    string Role) : ICommand<OrganizationMemberDto>;

internal sealed class UpdateOrganizationMemberRoleCommandValidator
    : AbstractValidator<UpdateOrganizationMemberRoleCommand>
{
    public UpdateOrganizationMemberRoleCommandValidator()
    {
        RuleFor(x => x.MemberId)
            .NotEmpty().WithErrorCode("Organization.MemberNotFound");

        RuleFor(x => x.Role)
            .Must(role => SystemRoles.All.Contains(role, StringComparer.Ordinal))
            .WithErrorCode("Organization.InvalidRole");
    }
}

internal sealed class UpdateOrganizationMemberRoleCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    IOrganizationMemberRepository memberRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateOrganizationMemberRoleCommand, OrganizationMemberDto>
{
    public async Task<Result<OrganizationMemberDto>> HandleAsync(
        UpdateOrganizationMemberRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved)
        {
            return Result.Failure<OrganizationMemberDto>(OrganizationErrors.TenantNotResolved);
        }

        // Tenant-filtered query: returns null if the member belongs to another organization!
        var member = await memberRepository.GetByIdForCurrentTenantAsync(command.MemberId, cancellationToken);
        if (member is null)
        {
            return Result.Failure<OrganizationMemberDto>(OrganizationErrors.MemberNotFound);
        }

        if (currentUser.UserId.HasValue && member.UserId == currentUser.UserId.Value)
        {
            return Result.Failure<OrganizationMemberDto>(OrganizationErrors.CannotChangeOwnRole);
        }

        var changeResult = member.ChangeRole(command.Role);
        if (changeResult.IsFailure)
        {
            return Result.Failure<OrganizationMemberDto>(changeResult.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new OrganizationMemberDto(
            member.Id,
            member.UserId,
            member.User.Email,
            member.User.FullName,
            member.Role,
            member.User.IsActive,
            member.JoinedAtUtc));
    }
}
