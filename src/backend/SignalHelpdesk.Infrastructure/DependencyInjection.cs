using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using SignalHelpdesk.Application.Abstractions.Localization;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Behaviors;
using SignalHelpdesk.Infrastructure.Localization;
using SignalHelpdesk.Infrastructure.Messaging;
using SignalHelpdesk.Infrastructure.Persistence;
using SignalHelpdesk.Infrastructure.Tenancy;

namespace SignalHelpdesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<ICurrentCultureProvider, CurrentCultureProvider>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        var postgresConnection = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=signal_helpdesk;Username=postgres;Password=postgres";

        var redisConnection = configuration.GetConnectionString("Redis")
            ?? "localhost:6379,abortConnect=false";

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(postgresConnection));

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "signal-helpdesk:";
        });

        var healthChecks = services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy("API process is running."), tags: ["live"]);

        healthChecks
            .AddNpgSql(postgresConnection, name: "postgresql", tags: ["ready"])
            .AddRedis(redisConnection, name: "redis", tags: ["ready"]);

        ConfigureOpenTelemetry(services, configuration);

        return services;
    }

    private static void ConfigureOpenTelemetry(IServiceCollection services, IConfiguration configuration)
    {
        var serviceName = configuration["OpenTelemetry:ServiceName"] ?? "SignalHelpdesk.Api";
        var otlpEndpoint = configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

        var otelBuilder = services.AddOpenTelemetry()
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
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    metrics.AddOtlpExporter();
                }
            });
    }
}
