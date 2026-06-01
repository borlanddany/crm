using CRM.Application.Interfaces;
using CRM.Infrastructure.Cache;
using CRM.Infrastructure.Keycloak;
using CRM.Infrastructure.Permissions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace CRM.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all infrastructure services: Valkey and Keycloak admin client.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Valkey ─────────────────────────────────────────────────────────────
        // Aspire injects ConnectionStrings__valkey; docker-compose uses Valkey__ConnectionString.
        var redisConnectionString =
            configuration.GetConnectionString("valkey")
            ?? configuration["Valkey:ConnectionString"]
            ?? "localhost:6379";

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(redisConnectionString));

        services.AddSingleton<IPermissionCache, RedisPermissionCache>();

        // ── Keycloak ───────────────────────────────────────────────────────────
        // Use explicit property assignment instead of Configure<T>(IConfiguration):
        // the IConfiguration overload uses reflection which is not AOT-compatible.
        services.Configure<KeycloakSettings>(opts =>
        {
            var sec = configuration.GetSection("Keycloak");
            opts.BaseUrl      = sec["BaseUrl"]      ?? "http://localhost:8080";
            opts.Realm        = sec["Realm"]        ?? "crm";
            opts.ClientId     = sec["ClientId"]     ?? "crm-backend";
            opts.ClientSecret = sec["ClientSecret"] ?? string.Empty;
            opts.AdminRealm   = sec["AdminRealm"]   ?? "master";
        });

        services.AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>(client =>
        {
            var baseUrl = configuration["Keycloak:BaseUrl"] ?? "http://localhost:8080";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // ── Permissions ────────────────────────────────────────────────────────
        services.AddScoped<IPermissionService, PermissionService>();

        return services;
    }
}
