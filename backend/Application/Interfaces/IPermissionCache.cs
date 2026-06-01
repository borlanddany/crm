namespace CRM.Application.Interfaces;

/// <summary>
/// Thin key-value cache abstraction used by <see cref="IPermissionService"/>.
/// Decouples the service from StackExchange.Redis and enables AOT-safe testing.
/// </summary>
public interface IPermissionCache
{
    Task<string?> GetAsync(string key, CancellationToken ct = default);
    Task SetAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
    Task DeleteByPatternAsync(string pattern, CancellationToken ct = default);
}
