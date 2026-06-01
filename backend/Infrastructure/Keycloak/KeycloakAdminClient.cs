using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CRM.Infrastructure.Keycloak;

/// <summary>
/// Settings read from appsettings.json → Keycloak section.
/// </summary>
public sealed class KeycloakSettings
{
    public string BaseUrl { get; set; } = "http://localhost:8080";
    public string Realm { get; set; } = "crm";
    /// <summary>Backend service-account client ID.</summary>
    public string ClientId { get; set; } = "crm-backend";
    public string ClientSecret { get; set; } = string.Empty;
    public string AdminRealm { get; set; } = "master";
}

/// <summary>Abstraction used by PermissionService (and mockable in tests).</summary>
public interface IKeycloakAdminClient
{
    /// <summary>Returns the list of realm role names assigned to the user.</summary>
    Task<IReadOnlyList<string>> GetUserRolesAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Returns the names of roles that are composites of the given role —
    /// i.e. the permission roles granted transitively by a business role.
    /// </summary>
    Task<IReadOnlyList<string>> GetRoleCompositesAsync(string roleName, CancellationToken ct = default);
}

/// <summary>
/// HttpClient wrapper that calls the Keycloak Admin REST API using
/// client-credentials (machine-to-machine) authentication.
/// </summary>
public sealed class KeycloakAdminClient : IKeycloakAdminClient
{
    private readonly HttpClient _http;
    private readonly KeycloakSettings _settings;
    private readonly ILogger<KeycloakAdminClient> _logger;

    // Simple in-process token cache to avoid a token request on every call
    private string? _cachedToken;
    private DateTimeOffset _tokenExpiry = DateTimeOffset.MinValue;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    public KeycloakAdminClient(
        HttpClient http,
        IOptions<KeycloakSettings> options,
        ILogger<KeycloakAdminClient> logger)
    {
        _http = http;
        _settings = options.Value;
        _logger = logger;
    }

    // ── IKeycloakAdminClient ───────────────────────────────────────────────────

    public async Task<IReadOnlyList<string>> GetUserRolesAsync(
        string userId, CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);
        var url = $"{_settings.BaseUrl}/admin/realms/{_settings.Realm}/users/{userId}/role-mappings/realm";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);

        var roles = doc.RootElement.EnumerateArray()
            .Select(r => r.GetProperty("name").GetString() ?? string.Empty)
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();

        _logger.LogDebug("User {UserId} has realm roles: {Roles}", userId, string.Join(", ", roles));
        return roles;
    }

    public async Task<IReadOnlyList<string>> GetRoleCompositesAsync(
        string roleName, CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);
        var encodedName = Uri.EscapeDataString(roleName);
        var url = $"{_settings.BaseUrl}/admin/realms/{_settings.Realm}/roles/{encodedName}/composites";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return [];

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);

        return doc.RootElement.EnumerateArray()
            .Select(r => r.GetProperty("name").GetString() ?? string.Empty)
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();
    }

    // ── Token acquisition ──────────────────────────────────────────────────────

    private async Task<string> GetAdminTokenAsync(CancellationToken ct)
    {
        if (_cachedToken is not null && DateTimeOffset.UtcNow < _tokenExpiry)
            return _cachedToken;

        await _tokenLock.WaitAsync(ct);
        try
        {
            // Double-checked locking
            if (_cachedToken is not null && DateTimeOffset.UtcNow < _tokenExpiry)
                return _cachedToken;

            var tokenUrl = $"{_settings.BaseUrl}/realms/{_settings.AdminRealm}/protocol/openid-connect/token";
            var body = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = _settings.ClientId,
                ["client_secret"] = _settings.ClientSecret,
            });

            using var response = await _http.PostAsync(tokenUrl, body, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            var accessToken = doc.RootElement.GetProperty("access_token").GetString()
                ?? throw new InvalidOperationException("Keycloak token response missing access_token");
            var expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32();

            _cachedToken = accessToken;
            _tokenExpiry = DateTimeOffset.UtcNow.AddSeconds(expiresIn - 30); // 30 s safety margin
            return _cachedToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }
}
