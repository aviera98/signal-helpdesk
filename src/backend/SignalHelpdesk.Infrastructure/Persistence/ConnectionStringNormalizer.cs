using Npgsql;

namespace SignalHelpdesk.Infrastructure.Persistence;

/// <summary>
/// Normalizes cloud-provided URI connection strings (such as Neon `postgresql://...`
/// and Upstash `rediss://...`) into native Npgsql and StackExchange.Redis formats.
/// </summary>
public static class ConnectionStringNormalizer
{
    public static string NormalizePostgres(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        var trimmed = connectionString.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Require
        };

        if (!string.IsNullOrWhiteSpace(uri.Query))
        {
            var queryParams = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var pair in queryParams)
            {
                var kv = pair.Split('=', 2);
                if (kv.Length == 2 &&
                    string.Equals(kv[0], "sslmode", StringComparison.OrdinalIgnoreCase) &&
                    Enum.TryParse<SslMode>(kv[1], ignoreCase: true, out var parsedSsl))
                {
                    builder.SslMode = parsedSsl;
                }
            }
        }

        return builder.ConnectionString;
    }

    public static string NormalizeRedis(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        var trimmed = connectionString.Trim();
        if (!trimmed.StartsWith("redis://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("rediss://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var useSsl = uri.Scheme.Equals("rediss", StringComparison.OrdinalIgnoreCase);
        var port = uri.Port > 0 ? uri.Port : 6379;
        var parts = new List<string> { $"{uri.Host}:{port}" };

        if (!string.IsNullOrWhiteSpace(uri.UserInfo))
        {
            var userInfo = uri.UserInfo.Split(':', 2);
            if (userInfo.Length == 2 && !string.IsNullOrEmpty(userInfo[1]))
            {
                if (!string.IsNullOrEmpty(userInfo[0]) && !string.Equals(userInfo[0], "default", StringComparison.OrdinalIgnoreCase))
                {
                    parts.Add($"user={Uri.UnescapeDataString(userInfo[0])}");
                }
                parts.Add($"password={Uri.UnescapeDataString(userInfo[1])}");
            }
            else if (userInfo.Length == 1 && !string.IsNullOrEmpty(userInfo[0]))
            {
                parts.Add($"password={Uri.UnescapeDataString(userInfo[0])}");
            }
        }

        if (useSsl)
        {
            parts.Add("ssl=true");
        }

        parts.Add("abortConnect=false");
        return string.Join(",", parts);
    }
}
