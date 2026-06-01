using CRM.Application.Interfaces;
using StackExchange.Redis;

namespace CRM.Infrastructure.Cache;

/// <summary>
/// Implements <see cref="IPermissionCache"/> using StackExchange.Redis / Valkey.
/// </summary>
public sealed class RedisPermissionCache : IPermissionCache
{
    private readonly IConnectionMultiplexer _redis;

    public RedisPermissionCache(IConnectionMultiplexer redis) => _redis = redis;

    public async Task<string?> GetAsync(string key, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var val = await db.StringGetAsync(key);
        return val.IsNullOrEmpty ? null : val.ToString();
    }

    public async Task SetAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        await db.StringSetAsync(key, value, (TimeSpan?)ttl, When.Always, CommandFlags.None);
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        await db.KeyDeleteAsync(key);
    }

    public async Task DeleteByPatternAsync(string pattern, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var server = _redis.GetServers().FirstOrDefault()
            ?? throw new InvalidOperationException("No Valkey server available");
        var keys = server.Keys(pattern: pattern).ToArray();
        if (keys.Length > 0)
            await db.KeyDeleteAsync(keys);
    }
}
