using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SignalHelpdesk.Infrastructure.Persistence;
using Xunit;

namespace SignalHelpdesk.IntegrationTests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string? _postgresConnectionString =
        Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");

    private readonly string? _redisConnectionString =
        Environment.GetEnvironmentVariable("TEST_REDIS_CONNECTION");

    private SqliteConnection? _sqliteConnection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        if (!string.IsNullOrWhiteSpace(_redisConnectionString))
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Redis"] = _redisConnectionString,
                    ["SignalR:UseRedisBackplane"] = "true"
                });
            });
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            if (!string.IsNullOrWhiteSpace(_postgresConnectionString))
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseNpgsql(_postgresConnectionString));
            }
            else
            {
                _sqliteConnection = new SqliteConnection("DataSource=:memory:");
                _sqliteConnection.Open();

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlite(_sqliteConnection));
            }
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!string.IsNullOrWhiteSpace(_postgresConnectionString))
        {
            await dbContext.Database.MigrateAsync();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }
    }

    public new async Task DisposeAsync()
    {
        if (_sqliteConnection is not null)
        {
            await _sqliteConnection.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
