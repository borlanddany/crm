using System.Text.Json;
using CRM.Infrastructure.Json;
using CRM.Infrastructure.Permissions;
using CRM.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace CRM.Tests.Unit.Services;

/// <summary>
/// Unit tests for <see cref="PermissionService"/>.
/// Uses hand-written AOT-compatible fakes instead of Moq.
/// </summary>
public class PermissionServiceTests
{
    private InMemoryPermissionCache _cache = null!;
    private FakeKeycloakAdminClient _keycloak = null!;
    private PermissionService _sut = null!;

    [Before(Test)]
    public void Setup()
    {
        _cache    = new InMemoryPermissionCache();
        _keycloak = new FakeKeycloakAdminClient();
        _sut      = new PermissionService(_cache, _keycloak, NullLogger<PermissionService>.Instance);
    }

    // ── Cache hit ──────────────────────────────────────────────────────────────

    [Test]
    public async Task GetPermissionsAsync_ReturnsCachedValue_WhenCacheHit()
    {
        const string userId = "user-abc-123";
        var perms = new List<string> { "perm:clients.read", "perm:tickets.read" };
        _cache.Seed($"perms:{userId}", JsonSerializer.Serialize(perms, CrmJsonContext.Default.ListString));

        var result = await _sut.GetPermissionsAsync(userId);

        result.Count.ShouldBe(2);
        result.ShouldContain("perm:clients.read");
        result.ShouldContain("perm:tickets.read");
        _keycloak.UserRolesCalls.ShouldBeEmpty("Keycloak must not be called on cache hit");
    }

    // ── Cache miss → Keycloak → write through ─────────────────────────────────

    [Test]
    public async Task GetPermissionsAsync_FetchesFromKeycloak_WhenCacheMiss()
    {
        const string userId = "user-xyz-456";
        _keycloak.SetUserRoles(userId, "role:manager");
        _keycloak.SetRoleComposites("role:manager",
            "perm:clients.read", "perm:clients.write",
            "perm:tickets.manage", "perm:tickets.read",
            "perm:employees.view", "perm:products.read");

        var result = await _sut.GetPermissionsAsync(userId);

        result.Count.ShouldBe(6);
        result.ShouldContain("perm:clients.read");
        result.ShouldContain("perm:tickets.manage");
        result.ShouldContain("perm:employees.view");

        _keycloak.UserRolesCalls.ShouldHaveSingleItem().ShouldBe(userId);

        var set = _cache.Sets.ShouldHaveSingleItem();
        set.Key.ShouldBe($"perms:{userId}");
        set.Ttl.ShouldBe(TimeSpan.FromMinutes(30));
    }

    // ── 30-minute TTL is honoured ─────────────────────────────────────────────

    [Test]
    public async Task GetPermissionsAsync_WritesToCacheWithThirtyMinuteTtl()
    {
        const string userId = "user-ttl-test";
        _keycloak.SetUserRoles(userId, "role:user");
        _keycloak.SetRoleComposites("role:user", "perm:clients.read");

        await _sut.GetPermissionsAsync(userId);

        _cache.Sets.ShouldHaveSingleItem().Ttl.ShouldBe(TimeSpan.FromMinutes(30));
    }

    // ── Flush single user ─────────────────────────────────────────────────────

    [Test]
    public async Task FlushPermissionsCacheAsync_DeletesSingleKey_WhenUserIdProvided()
    {
        const string userId = "user-flush-me";

        await _sut.FlushPermissionsCacheAsync(userId);

        _cache.Deletes.ShouldHaveSingleItem().ShouldBe($"perms:{userId}");
        _cache.PatternDeletes.ShouldBeEmpty();
    }

    // ── Input validation ──────────────────────────────────────────────────────

    [Test]
    public async Task GetPermissionsAsync_ThrowsArgumentException_WhenUserIdIsEmpty()
    {
        await Should.ThrowAsync<ArgumentException>(
            () => _sut.GetPermissionsAsync(string.Empty));
    }
}
