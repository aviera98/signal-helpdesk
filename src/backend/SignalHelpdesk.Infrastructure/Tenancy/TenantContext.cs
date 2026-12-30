using Microsoft.AspNetCore.Http;
using SignalHelpdesk.Application.Abstractions.Tenancy;

namespace SignalHelpdesk.Infrastructure.Tenancy;

internal sealed class TenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    public const string OrganizationClaimType = "org_id";

    public Guid? OrganizationId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var claimValue = user.FindFirst(OrganizationClaimType)?.Value;
            return Guid.TryParse(claimValue, out var claimOrgId) ? claimOrgId : null;
        }
    }
}
