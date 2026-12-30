using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Organizations.Common;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Organizations.GetMembers;

public sealed record GetOrganizationMembersQuery : IQuery<IReadOnlyList<OrganizationMemberDto>>;

internal sealed class GetOrganizationMembersQueryHandler(
    ITenantContext tenantContext,
    IOrganizationMemberRepository memberRepository)
    : IQueryHandler<GetOrganizationMembersQuery, IReadOnlyList<OrganizationMemberDto>>
{
    public async Task<Result<IReadOnlyList<OrganizationMemberDto>>> HandleAsync(
        GetOrganizationMembersQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved)
        {
            return Result.Failure<IReadOnlyList<OrganizationMemberDto>>(OrganizationErrors.TenantNotResolved);
        }

        var members = await memberRepository.GetAllForCurrentTenantAsync(cancellationToken);

        IReadOnlyList<OrganizationMemberDto> dtos = members
            .Select(m => new OrganizationMemberDto(
                m.Id,
                m.UserId,
                m.User.Email,
                m.User.FullName,
                m.Role,
                m.User.IsActive,
                m.JoinedAtUtc))
            .ToArray();

        return Result.Success(dtos);
    }
}
