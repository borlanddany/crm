using System.Text.Json;
using CRM.Application.Interfaces;
using CRM.Infrastructure.Json;
using CRM.Infrastructure.Keycloak;
using Microsoft.Extensions.Logging;

namespace CRM.Infrastructure.Permissions;

/// <summary>
/// Resolves a user's flat permission set by:
/// 1. Checking the Valkey cache (key: <c>perms:{userId}</c>).
/// 2. On a miss, fetching the user's realm roles from Keycloak Admin API,
///    then expanding each role's composites to collect permission strings.
/// 3. Writing the result back to Valkey with a 30-minute sliding TTL.
/// </summary>
public sealed class PermissionService : IPermissionService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);
    private const string CacheKeyPrefix = "perms:";
    private const string WildcardPattern = "perms:*";

    private readonly IPermissionCache _cache;
    private readonly IKeycloakAdminClient _keycloak;
    private readonly ILogger<PermissionService> _logger;

    public PermissionService(
        IPermissionCache cache,
        IKeycloakAdminClient keycloak,
        ILogger<PermissionService> logger)
    {
        _cache = cache;
        _keycloak = keycloak;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<string>> GetPermissionsAsync(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var cacheKey = $"{CacheKeyPrefix}{userId}";

        // ── Cache hit ──────────────────────────────────────────────────────────
        var cached = await _cache.GetAsync(cacheKey);
        if (cached is not null)
        {
            _logger.LogDebug("Permission cache hit for user {UserId}", userId);
            return JsonSerializer.Deserialize(cached, CrmJsonContext.Default.ListString) ?? [];
        }

        // ── Cache miss: fetch from Keycloak ────────────────────────────────────
        _logger.LogDebug("Permission cache miss for user {UserId} — fetching from Keycloak", userId);

        var roles = await _keycloak.GetUserRolesAsync(userId);

        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var role in roles)
        {
            if (role.StartsWith("perm:", StringComparison.OrdinalIgnoreCase))
            {
                permissions.Add(role);
                continue;
            }

            var composites = await _keycloak.GetRoleCompositesAsync(role);
            foreach (var composite in composites.Where(c =>
                c.StartsWith("perm:", StringComparison.OrdinalIgnoreCase)))
            {
                permissions.Add(composite);
            }
        }

        var result = permissions.ToList();

        // ── Write to cache ─────────────────────────────────────────────────────
        var serialized = JsonSerializer.Serialize(result, CrmJsonContext.Default.ListString);
        await _cache.SetAsync(cacheKey, serialized, CacheTtl);

        _logger.LogInformation("Cached {Count} permissions for user {UserId}", result.Count, userId);
        return result;
    }

    public async Task FlushPermissionsCacheAsync(string? userId = null)
    {
        if (userId is not null)
        {
            await _cache.DeleteAsync($"{CacheKeyPrefix}{userId}");
            _logger.LogInformation("Flushed permission cache for user {UserId}", userId);
            return;
        }

        await _cache.DeleteByPatternAsync(WildcardPattern);
        _logger.LogInformation("Flushed all permission cache entries");
    }
}
