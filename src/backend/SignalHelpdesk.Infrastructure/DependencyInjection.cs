using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using SignalHelpdesk.Application.Abstractions.Caching;
using SignalHelpdesk.Application.Abstractions.Demo;
using SignalHelpdesk.Application.Abstractions.Localization;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Sla;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Behaviors;
using SignalHelpdesk.Infrastructure.Caching;
using SignalHelpdesk.Infrastructure.Demo;
using SignalHelpdesk.Infrastructure.Localization;
using SignalHelpdesk.Infrastructure.Messaging;
using SignalHelpdesk.Infrastructure.Persistence;
using SignalHelpdesk.Infrastructure.Persistence.Repositories;
using SignalHelpdesk.Infrastructure.Realtime;
using SignalHelpdesk.Infrastructure.Security;
using SignalHelpdesk.Infrastructure.Sla;
using SignalHelpdesk.Infrastructure.Tenancy;
using StackExchange.Redis;

namespace SignalHelpdesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ICurrentCultureProvider, CurrentCultureProvider>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<ITokenProvider, JwtTokenProvider>();

        var rawPostgres = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=signal_helpdesk;Username=postgres;Password=postgres";

        var rawRedis = configuration.GetConnectionString("Redis")
            ?? "localhost:6379,abortConnect=false";

        var postgresConnection = ConnectionStringNormalizer.NormalizePostgres(rawPostgres);
        var redisConnection = ConnectionStringNormalizer.NormalizeRedis(rawRedis);

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(postgresConnection));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IOrganizationMemberRepository, OrganizationMemberRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ISlaPolicyRepository, SlaPolicyRepository>();
        services.AddScoped<IDashboardReadRepository, DashboardReadRepository>();
        services.AddScoped<IDemoDataSeeder, DemoDataSeeder>();

        services.AddMemoryCache();
        services.AddScoped<IHelpdeskRealtimeNotifier, SignalRHelpdeskRealtimeNotifier>();

        var useRedis = configuration.GetValue<bool>("SignalR:UseRedisBackplane");
        if (useRedis && !string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(redisConnection));
        }

        services.AddSingleton<ICacheService>(sp =>
            new RedisCacheService(
                sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
                sp.GetService<IConnectionMultiplexer>()));

        services.AddSingleton<ITicketPresenceTracker>(sp =>
            new RedisTicketPresenceTracker(sp.GetService<IConnectionMultiplexer>()));

        services.AddSingleton<ISlaMonitorService, SlaMonitorService>();
        services.AddHostedService<SlaMonitorBackgroundService>();

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "signal-helpdesk:";
        });

        ConfigureAuthentication(services, configuration);

        var healthChecks = services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy("API process is running."), tags: ["live"]);

        healthChecks.AddNpgSql(postgresConnection, name: "postgresql", tags: ["ready"]);

        if (useRedis && !string.IsNullOrWhiteSpace(redisConnection))
        {
            healthChecks.AddRedis(redisConnection, name: "redis", tags: ["ready"]);
        }

        ConfigureOpenTelemetry(services, configuration);

        return services;
    }

    private static void ConfigureAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey));

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = signingKey,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role
                };

                // Allow SignalR WebSocket connections on /hubs/* to authenticate via access_token query string.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });
    }

    private static void ConfigureOpenTelemetry(IServiceCollection services, IConfiguration configuration)
    {
        var serviceName = configuration["OpenTelemetry:ServiceName"] ?? "SignalHelpdesk.Api";
        var otlpEndpoint = configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(ApplicationTelemetry.ActivitySourceName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    tracing.AddOtlpExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(ApplicationTelemetry.MeterName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    metrics.AddOtlpExporter();
                }
            });
    }
}
