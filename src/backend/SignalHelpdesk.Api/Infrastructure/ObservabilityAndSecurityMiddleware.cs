using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Serilog.Context;

namespace SignalHelpdesk.Api.Infrastructure;

/// <summary>
/// Propagates or generates an <c>X-Correlation-Id</c>, attaches baseline HTTP security headers,
/// and enriches Serilog's <see cref="LogContext"/> with tenant and user identifiers for every request.
/// Must run after <c>UseAuthentication()</c> so JWT claims (<c>org_id</c>, <c>sub</c>) are populated.
/// </summary>
internal sealed class ObservabilityAndSecurityMiddleware(RequestDelegate next)
{
    public const string CorrelationIdHeader = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = context.TraceIdentifier;
        }

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdHeader] = correlationId;
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            return Task.CompletedTask;
        });

        var orgId = context.User.FindFirstValue("org_id") ?? "anonymous";
        var userId = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "anonymous";

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("OrganizationId", orgId))
        using (LogContext.PushProperty("UserId", userId))
        {
            await next(context);
        }
    }
}
