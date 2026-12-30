using Microsoft.AspNetCore.Http;
using SignalHelpdesk.Application.Abstractions.Tenancy;

namespace SignalHelpdesk.Infrastructure.Tenancy;

internal sealed class TenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    public const string OrganizationClaimType = "org_id";
    public const string OrganizationHeaderName = "X-Organization-Id";

    public Guid? OrganizationId
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext is null)
            {
                return null;
            }

            var claimValue = httpContext.User.FindFirst(OrganizationClaimType)?.Value;
            if (Guid.TryParse(claimValue, out var claimOrgId))
            {
                return claimOrgId;
            }

            if (httpContext.Request.Headers.TryGetValue(OrganizationHeaderName, out var headerValue) &&
                Guid.TryParse(headerValue.FirstOrDefault(), out var headerOrgId))
            {
                return headerOrgId;
            }

            return null;
        }
    }
}
