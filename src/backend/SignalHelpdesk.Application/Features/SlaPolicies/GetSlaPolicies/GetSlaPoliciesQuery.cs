using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.SlaPolicies.GetSlaPolicies;

public sealed record GetSlaPoliciesQuery : IQuery<IReadOnlyList<SlaPolicyDto>>;

internal sealed class GetSlaPoliciesQueryHandler(
    ITenantContext tenantContext,
    ISlaPolicyRepository slaPolicyRepository)
    : IQueryHandler<GetSlaPoliciesQuery, IReadOnlyList<SlaPolicyDto>>
{
    public async Task<Result<IReadOnlyList<SlaPolicyDto>>> HandleAsync(
        GetSlaPoliciesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.IsResolved)
        {
            return Result.Failure<IReadOnlyList<SlaPolicyDto>>(OrganizationErrors.TenantNotResolved);
        }

        var policies = await slaPolicyRepository.GetAllForCurrentTenantAsync(cancellationToken);
        IReadOnlyList<SlaPolicyDto> dtos = policies
            .OrderByDescending(p => p.Priority)
            .Select(SlaPolicyDto.FromEntity)
            .ToArray();

        return Result.Success(dtos);
    }
}
