using Microsoft.AspNetCore.Http;
using SignalHelpdesk.Application.Abstractions.Tenancy;

namespace SignalHelpdesk.Infrastructure.Tenancy;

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
