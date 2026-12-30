using FluentAssertions;
using SignalHelpdesk.Infrastructure.Persistence;
using Xunit;

namespace SignalHelpdesk.UnitTests;

public sealed class ConnectionStringNormalizerTests
{
    [Fact]
    public void NormalizePostgres_ShouldConvertNeonUriToNpgsqlConnectionString()
    {
        var neonUri = "postgresql://neondb_owner:my%23secret@ep-cool-sky.us-east-2.aws.neon.tech/neondb?sslmode=require";

        var normalized = ConnectionStringNormalizer.NormalizePostgres(neonUri);

        normalized.Should().Contain("Host=ep-cool-sky.us-east-2.aws.neon.tech");
        normalized.Should().Contain("Database=neondb");
        normalized.Should().Contain("Username=neondb_owner");
        normalized.Should().Contain("Password=my#secret");
        normalized.Should().Contain("SSL Mode=Require");
    }

    [Fact]
    public void NormalizePostgres_WhenAlreadyKeyValue_ShouldPassThrough()
    {
        const string kv = "Host=localhost;Port=5432;Database=signal_helpdesk;Username=postgres;Password=postgres";

        ConnectionStringNormalizer.NormalizePostgres(kv).Should().Be(kv);
    }

    [Fact]
    public void NormalizeRedis_ShouldConvertUpstashTlsUriToStackExchangeFormat()
    {
        var upstashUri = "rediss://default:topsecret123@usw1-bright-owl-34567.upstash.io:6379";

        var normalized = ConnectionStringNormalizer.NormalizeRedis(upstashUri);

        normalized.Should().Be("usw1-bright-owl-34567.upstash.io:6379,password=topsecret123,ssl=true,abortConnect=false");
    }
}
