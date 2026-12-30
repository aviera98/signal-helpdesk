using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Auth.GetCurrentUser;

public sealed record GetCurrentUserQuery : IQuery<AuthenticatedUserDto>;

internal sealed class GetCurrentUserQueryHandler(
    ICurrentUser currentUser,
    IUserRepository userRepository,
    IOrganizationMemberRepository memberRepository)
    : IQueryHandler<GetCurrentUserQuery, AuthenticatedUserDto>
{
    public async Task<Result<AuthenticatedUserDto>> HandleAsync(
        GetCurrentUserQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || !currentUser.UserId.HasValue || !currentUser.OrganizationId.HasValue)
        {
            return Result.Failure<AuthenticatedUserDto>(AuthErrors.Unauthenticated);
        }

        var user = await userRepository.GetByIdAsync(currentUser.UserId.Value, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return Result.Failure<AuthenticatedUserDto>(AuthErrors.UserInactive);
        }

        var membership = await memberRepository.GetByUserAndOrganizationAsync(
            user.Id,
            currentUser.OrganizationId.Value,
            cancellationToken);

        if (membership is null)
        {
            return Result.Failure<AuthenticatedUserDto>(AuthErrors.MembershipNotFound);
        }

        return Result.Success(new AuthenticatedUserDto(
            user.Id,
            user.Email,
            user.FullName,
            membership.Role,
            new OrganizationSummaryDto(
                membership.Organization.Id,
                membership.Organization.Name,
                membership.Organization.Slug)));
    }
}
