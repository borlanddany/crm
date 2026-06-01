using CRM.Application.Interfaces;

namespace CRM.Tests.Unit.Fakes;

internal sealed class InMemoryPermissionCache : IPermissionCache
{
    private readonly Dictionary<string, string> _store = new();

    public List<(string Key, string Value, TimeSpan Ttl)> Sets { get; } = [];
    public List<string> Deletes { get; } = [];
    public List<string> PatternDeletes { get; } = [];

    public Task<string?> GetAsync(string key, CancellationToken ct = default)
        => Task.FromResult(_store.TryGetValue(key, out var v) ? v : (string?)null);

    public Task SetAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default)
    {
        _store[key] = value;
        Sets.Add((key, value, ttl));
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        _store.Remove(key);
        Deletes.Add(key);
        return Task.CompletedTask;
    }

    public Task DeleteByPatternAsync(string pattern, CancellationToken ct = default)
    {
        PatternDeletes.Add(pattern);
        var prefix = pattern.TrimEnd('*');
        foreach (var k in _store.Keys.Where(k => k.StartsWith(prefix)).ToList())
            _store.Remove(k);
        return Task.CompletedTask;
    }

    public void Seed(string key, string value) => _store[key] = value;
}
