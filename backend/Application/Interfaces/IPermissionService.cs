namespace CRM.Application.Interfaces;

/// <summary>
/// Provides resolved permission strings for an authenticated user,
/// backed by a Valkey cache and sourced from the Keycloak Admin API.
/// </summary>
public interface IPermissionService
{
    /// <summary>
    /// Returns the flat set of permission strings (e.g. "perm:clients.read")
    /// for the given Keycloak user ID.  Results are cached for 30 minutes.
    /// </summary>
    Task<IReadOnlyCollection<string>> GetPermissionsAsync(string userId);

    /// <summary>
    /// Evicts the cached permissions for the specified user, or all users when
    /// <paramref name="userId"/> is <c>null</c>.
    /// </summary>
    Task FlushPermissionsCacheAsync(string? userId = null);
}
