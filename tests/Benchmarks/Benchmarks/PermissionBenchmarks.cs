using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using CRM.Application.Interfaces;
using CRM.Infrastructure.Json;
using CRM.Infrastructure.Keycloak;
using CRM.Infrastructure.Permissions;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace CRM.Benchmarks.Benchmarks;

/// <summary>
/// Measures <see cref="PermissionService"/> hot paths: cache hit, cache miss (Keycloak round-trip),
/// single-user flush, and full flush.
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class PermissionBenchmarks
{
    private PermissionService _hitSvc  = null!;
    private PermissionService _missSvc = null!;

    [GlobalSetup]
    public void Setup()
    {
        var kc = new StubKeycloakClient();
        _hitSvc  = new PermissionService(new AlwaysHitCache(),  kc, NullLogger<PermissionService>.Instance);
        _missSvc = new PermissionService(new AlwaysMissCache(), kc, NullLogger<PermissionService>.Instance);
    }

    [Benchmark(Baseline = true)]
    public Task<IReadOnlyCollection<string>> GetPermissions_CacheHit()
        => _hitSvc.GetPermissionsAsync("user-1");

    [Benchmark]
    public Task<IReadOnlyCollection<string>> GetPermissions_CacheMiss()
        => _missSvc.GetPermissionsAsync("user-1");

    [Benchmark]
    public Task FlushSingleUser()
        => _missSvc.FlushPermissionsCacheAsync("user-1");

    [Benchmark]
    public Task FlushAll()
        => _missSvc.FlushPermissionsCacheAsync();

    // ── Inline fakes ──────────────────────────────────────────────────────────

    private sealed class AlwaysHitCache : IPermissionCache
    {
        private readonly string _json = JsonSerializer.Serialize(
            new List<string> { "perm:clients.read", "perm:clients.write",
                               "perm:tickets.manage", "perm:tickets.read",
                               "perm:employees.view", "perm:products.read" },
            CrmJsonContext.Default.ListString);

        public Task<string?> GetAsync(string key, CancellationToken ct = default)
            => Task.FromResult<string?>(_json);
        public Task SetAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default)
            => Task.CompletedTask;
        public Task DeleteAsync(string key, CancellationToken ct = default)
            => Task.CompletedTask;
        public Task DeleteByPatternAsync(string pattern, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class AlwaysMissCache : IPermissionCache
    {
        public Task<string?> GetAsync(string key, CancellationToken ct = default)
            => Task.FromResult<string?>(null);
        public Task SetAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default)
            => Task.CompletedTask;
        public Task DeleteAsync(string key, CancellationToken ct = default)
            => Task.CompletedTask;
        public Task DeleteByPatternAsync(string pattern, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class StubKeycloakClient : IKeycloakAdminClient
    {
        private static readonly IReadOnlyList<string> _roles = ["role:manager"];
        private static readonly IReadOnlyList<string> _perms =
        [
            "perm:clients.read", "perm:clients.write", "perm:tickets.manage",
            "perm:tickets.read", "perm:employees.view", "perm:products.read",
        ];

        public Task<IReadOnlyList<string>> GetUserRolesAsync(string userId, CancellationToken ct = default)
            => Task.FromResult(_roles);
        public Task<IReadOnlyList<string>> GetRoleCompositesAsync(string roleName, CancellationToken ct = default)
            => Task.FromResult(_perms);
    }
}
