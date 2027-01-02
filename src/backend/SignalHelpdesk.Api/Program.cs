using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Serilog;
using SignalHelpdesk.Api.Authorization;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application;
using SignalHelpdesk.Domain.Localization;
using SignalHelpdesk.Infrastructure;
using SignalHelpdesk.Infrastructure.Persistence;
using SignalHelpdesk.Infrastructure.Realtime;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfig) =>
    loggerConfig
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console());

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Request localization aligns backend responses and error handling with the frontend's 4 supported locales
// via the Accept-Language header (en, es, pt, zh-CN).
builder.Services.AddLocalization();
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    string[] supportedCultures = ["en", "es", "pt", "zh-CN", "zh"];
    options
        .SetDefaultCulture(SupportedLocales.Default)
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);
    options.FallBackToParentCultures = true;
    options.FallBackToParentUICultures = true;
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://localhost:3000"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddAuthorization(AuthorizationPolicies.Configure);

// Fixed-window rate limiter protecting auth endpoints (login/register/demo) against brute-force abuse.
// Returns RFC 9457 ProblemDetails with errorCode "RateLimit.Exceeded" so the UI can localize 429 errors.
var authRatePermitLimit = builder.Environment.IsEnvironment("Testing")
    ? 10_000
    : builder.Configuration.GetValue("RateLimiting:AuthRequestsPerMinute", 40);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Rate limit exceeded. Please wait a moment before retrying.",
            Instance = context.HttpContext.Request.Path
        };
        problem.Extensions["errorCode"] = "RateLimit.Exceeded";
        problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    };

    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = authRatePermitLimit;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
var signalRBuilder = builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors =
        builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing");
});
// Attach the Redis backplane only when explicitly enabled so single-instance free-tier deploys
// can run without Redis while multi-replica deployments scale WebSockets horizontally.
if (builder.Configuration.GetValue<bool>("SignalR:UseRedisBackplane"))
{
    var rawRedisConn = builder.Configuration.GetConnectionString("Redis");
    if (!string.IsNullOrWhiteSpace(rawRedisConn))
    {
        var normalizedRedis = ConnectionStringNormalizer.NormalizeRedis(rawRedisConn);
        signalRBuilder.AddStackExchangeRedis(normalizedRedis, options =>
        {
            options.Configuration.ChannelPrefix = RedisChannel.Literal("signal-helpdesk");
        });
    }
}

// Trust reverse-proxy forwarded headers (Render, Fly.io, Nginx) so HTTPS scheme and client IPs
// are preserved behind TLS-terminating cloud load balancers.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddOpenApi();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Automatically apply pending EF Core PostgreSQL migrations on startup in non-test environments
// (e.g., Docker Compose, Render, Fly.io) so the schema is always synchronized before serving traffic.
if (!app.Environment.IsEnvironment("Testing"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (dbContext.Database.IsNpgsql())
    {
        await dbContext.Database.MigrateAsync();
    }
}

// Middleware order is intentional:
// 1. ForwardedHeaders first so downstream middleware sees the real client IP & HTTPS scheme.
// 2. ExceptionHandler early to catch unhandled errors across the full pipeline.
// 3. CORS before Auth so preflight OPTIONS requests succeed without a JWT.
// 4. ObservabilityAndSecurityMiddleware after Authentication so Serilog LogContext can read org_id/sub claims.
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseRequestLocalization();
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseMiddleware<ObservabilityAndSecurityMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.MapHub<HelpdeskHub>("/hubs/helpdesk");

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();

public partial class Program;
