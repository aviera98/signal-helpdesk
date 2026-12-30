using Microsoft.AspNetCore.Authorization;
using SignalHelpdesk.Domain.Authorization;

namespace SignalHelpdesk.Api.Authorization;

public static class AuthorizationPolicies
{
    public const string RequireOrgAdmin = "RequireOrgAdmin";
    public const string RequireStaff = "RequireStaff";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(RequireOrgAdmin, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(SystemRoles.Owner, SystemRoles.Admin));

        options.AddPolicy(RequireStaff, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(SystemRoles.Owner, SystemRoles.Admin, SystemRoles.Agent));
    }
}
