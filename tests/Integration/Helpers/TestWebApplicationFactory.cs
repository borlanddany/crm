using System.Collections.Concurrent;
using CRM.Persistence;
using CRM.Persistence.SeedData;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace CRM.Tests.Integration.Helpers;

/// <summary>
/// Integration-test host using Testcontainers for PostgreSQL and Valkey.
/// Captures EF Core SQL statements in <see cref="SqlLogs"/> for assertion in tests.
/// </summary>
public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    static TestWebApplicationFactory()
    {
        // On Windows with Docker Desktop the active context may be 'desktop-linux'
        // (npipe://./pipe/dockerDesktopLinuxEngine), but Testcontainers auto-detection
        // falls back to the default 'docker_engine' pipe which may not be active.
        // Set DOCKER_HOST if not already configured so Testcontainers resolves correctly.
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOCKER_HOST"))
            && OperatingSystem.IsWindows())
        {
            foreach (var pipe in new[] { "dockerDesktopLinuxEngine", "docker_engine" })
            {
                if (File.Exists($@"\\.\pipe\{pipe}"))
                {
                    Environment.SetEnvironmentVariable("DOCKER_HOST", $"npipe://./pipe/{pipe}");
                    break;
                }
            }
        }
    }
    // ── Containers ─────────────────────────────────────────────────────────────
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("crm_test")
        .WithUsername("crm")
        .WithPassword("crm_test_pass")
        .Build();

    private readonly RedisContainer _valkey = new RedisBuilder("valkey/valkey:9.0-alpine")
        .Build();

    // ── SQL capture ────────────────────────────────────────────────────────────

    /// <summary>Collects SQL log lines emitted by EF Core during tests.</summary>
    public ConcurrentBag<string> SqlLogs { get; } = new();

    // ── IAsyncLifetime ─────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _valkey.StartAsync());
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _valkey.DisposeAsync();
    }

    // ── WebApplicationFactory ──────────────────────────────────────────────────

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // ── Replace DbContext ──────────────────────────────────────────────
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            var sqlBag = SqlLogs; // capture reference for closure

            services.AddDbContext<AppDbContext>(options =>
                options
                    .UseNpgsql(_postgres.GetConnectionString())
                    .LogTo(
                        msg => sqlBag.Add(msg),
                        LogLevel.Information,
                        Microsoft.EntityFrameworkCore.Diagnostics.DbContextLoggerOptions.None)
                    .EnableSensitiveDataLogging());

            // ── Replace Redis ──────────────────────────────────────────────────
            services.RemoveAll<IConnectionMultiplexer>();
            services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(_valkey.GetConnectionString()));

            // ── Disable authentication for most integration tests ──────────────
            services.AddAuthentication("TestScheme")
                .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions,
                           NoOpAuthHandler>("TestScheme", _ => { });
        });
    }

    /// <summary>
    /// Applies EF migrations and seeds reference data.
    /// Call once per test class, not per test.
    /// </summary>
    public async Task SeedDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // EnsureCreatedAsync creates schema directly from EF model (no migrations needed for tests)
        // EnsureCreatedAsync uses design-time model building which requires dynamic code.
        // Acceptable in tests: we use InMemory schema creation, not migrations.
#pragma warning disable IL3050
        await db.Database.EnsureCreatedAsync();
#pragma warning restore IL3050
        await DataSeeder.SeedAsync(db);
    }
}

// ── No-op auth handler (allows all requests without a real JWT) ────────────────

internal sealed class NoOpAuthHandler :
    Microsoft.AspNetCore.Authentication.AuthenticationHandler<
        Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions>
{
    public NoOpAuthHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<
            Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<Microsoft.AspNetCore.Authentication.AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, "test-user-id"),
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "Test User"),
        };
        var identity  = new System.Security.Claims.ClaimsIdentity(claims, "TestScheme");
        var principal = new System.Security.Claims.ClaimsPrincipal(identity);
        var ticket    = new Microsoft.AspNetCore.Authentication.AuthenticationTicket(principal, "TestScheme");
        return Task.FromResult(Microsoft.AspNetCore.Authentication.AuthenticateResult.Success(ticket));
    }
}
