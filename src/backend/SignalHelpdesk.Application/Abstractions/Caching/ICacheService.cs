namespace SignalHelpdesk.Application.Abstractions.Caching;

public static class CacheKeys
{
    public static string DashboardSummary(Guid organizationId) => $"dashboard:summary:{organizationId}";
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default) where T : class;
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
