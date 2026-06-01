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

namespace CRM.Tests.Functional.Helpers;

/// <summary>
/// Functional-test host using Testcontainers for PostgreSQL and Valkey.
/// Exercises the full API stack end-to-end: auth bypass allows focusing on business logic.
/// </summary>
public sealed class FunctionalTestFactory : WebApplicationFactory<Program>
{
    static FunctionalTestFactory()
    {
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

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("crm_functional")
        .WithUsername("crm")
        .WithPassword("crm_test_pass")
        .Build();

    private readonly RedisContainer _valkey = new RedisBuilder("valkey/valkey:9.0-alpine")
        .Build();

    public ConcurrentBag<string> SqlLogs { get; } = new();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _valkey.StartAsync());
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _valkey.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            var sqlBag = SqlLogs;
            services.AddDbContext<AppDbContext>(options =>
                options
                    .UseNpgsql(_postgres.GetConnectionString())
                    .LogTo(msg => sqlBag.Add(msg), LogLevel.Information,
                        Microsoft.EntityFrameworkCore.Diagnostics.DbContextLoggerOptions.None)
                    .EnableSensitiveDataLogging());

            services.RemoveAll<IConnectionMultiplexer>();
            services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(_valkey.GetConnectionString()));

            services.AddAuthentication("TestScheme")
                .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions,
                           NoOpAuthHandler>("TestScheme", _ => { });
        });
    }

    public async Task SeedDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
#pragma warning disable IL3050
        await db.Database.EnsureCreatedAsync();
#pragma warning restore IL3050
        await DataSeeder.SeedAsync(db);
    }
}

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
