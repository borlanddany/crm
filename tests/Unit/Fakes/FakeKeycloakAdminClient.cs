using CRM.Infrastructure.Keycloak;

namespace CRM.Tests.Unit.Fakes;

internal sealed class FakeKeycloakAdminClient : IKeycloakAdminClient
{
    private readonly Dictionary<string, IReadOnlyList<string>> _userRoles = new();
    private readonly Dictionary<string, IReadOnlyList<string>> _composites = new();

    public List<string> UserRolesCalls { get; } = [];
    public List<string> CompositesCalls { get; } = [];

    public void SetUserRoles(string userId, params string[] roles)
        => _userRoles[userId] = roles;

    public void SetRoleComposites(string roleName, params string[] composites)
        => _composites[roleName] = composites;

    public Task<IReadOnlyList<string>> GetUserRolesAsync(string userId, CancellationToken ct = default)
    {
        UserRolesCalls.Add(userId);
        return Task.FromResult(_userRoles.TryGetValue(userId, out var r) ? r : (IReadOnlyList<string>)[]);
    }

    public Task<IReadOnlyList<string>> GetRoleCompositesAsync(string roleName, CancellationToken ct = default)
    {
        CompositesCalls.Add(roleName);
        return Task.FromResult(_composites.TryGetValue(roleName, out var c) ? c : (IReadOnlyList<string>)[]);
    }
}
