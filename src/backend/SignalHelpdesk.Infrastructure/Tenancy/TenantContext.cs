using Microsoft.AspNetCore.Http;
using SignalHelpdesk.Application.Abstractions.Tenancy;

namespace SignalHelpdesk.Infrastructure.Tenancy;

/// <summary>
/// Scoped multi-tenant resolver consumed by EF Core Global Query Filters (fail-closed).
/// Reads the signed JWT <c>org_id</c> claim during HTTP requests, and allows explicit tenant binding
/// via <see cref="SetTenant"/> for background workers and SignalR hub invocations where HttpContext is absent.
/// </summary>
internal sealed class TenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    public const string OrganizationClaimType = "org_id";
    private Guid? _explicitTenantId;

    public Guid? OrganizationId
    {
        get
        {
            if (_explicitTenantId.HasValue)
            {
                return _explicitTenantId.Value;
            }

            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var claimValue = user.FindFirst(OrganizationClaimType)?.Value;
            return Guid.TryParse(claimValue, out var claimOrgId) ? claimOrgId : null;
        }
    }

    public void SetTenant(Guid organizationId) => _explicitTenantId = organizationId;
}
