using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CRM.Tests.Integration.Helpers;

namespace CRM.Tests.Integration.GraphQL;

/// <summary>
/// Integration tests for the <c>clients</c> GraphQL query.
/// Verifies HotChocolate filtering and EF Core projection (column pruning).
/// </summary>
public class ClientsQueryTests
{
    private static TestWebApplicationFactory _factory = null!;
    private static HttpClient _client = null!;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    [Before(Class)]
    public static async Task ClassSetup()
    {
        _factory = new TestWebApplicationFactory();
        await _factory.InitializeAsync();          // start Postgres + Valkey containers
        await _factory.SeedDatabaseAsync();        // seed once; all tests are read-only
        _client = _factory.CreateClient();
    }

    [After(Class)]
    public static async Task ClassTeardown()
    {
        _client.Dispose();
        await _factory.DisposeAsync();             // stop containers
        _factory.Dispose();                        // shut down test server
    }

    // ── Helper ─────────────────────────────────────────────────────────────────

    private async Task<JsonDocument> ExecuteGraphQlAsync(string query, object? variables = null)
    {
        var payload = JsonSerializer.Serialize(new GraphQlRequest(query), TestJsonContext.Default.GraphQlRequest);
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/graphql", content);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json);
    }

    // ── Tests ──────────────────────────────────────────────────────────────────

    [Test]
    public async Task GetClients_ReturnsAllClients_WhenNoFilter()
    {
        const string query = """
            query {
              clients {
                id
                name
                email
              }
            }
            """;

        using var doc = await ExecuteGraphQlAsync(query);

        var clients = doc.RootElement
            .GetProperty("data")
            .GetProperty("clients")
            .EnumerateArray()
            .ToList();

        clients.Count.ShouldBeGreaterThanOrEqualTo(20,
            $"Expected at least 20 seeded clients, got {clients.Count}");

        foreach (var c in clients)
        {
            c.TryGetProperty("id",    out _).ShouldBeTrue("id missing");
            c.TryGetProperty("name",  out _).ShouldBeTrue("name missing");
            c.TryGetProperty("email", out _).ShouldBeTrue("email missing");
        }
    }

    [Test]
    public async Task GetClients_WithDepartmentFilter_ProjectsOnlyRequestedColumns()
    {
        // Query only id, name, phone — verifies HotChocolate projection prunes columns
        const string query = """
            query {
              clients(where: { departmentId: { eq: 1 } }) {
                id
                name
                phone
              }
            }
            """;

        _factory.SqlLogs.Clear();

        using var doc = await ExecuteGraphQlAsync(query);

        var data = doc.RootElement.GetProperty("data");
        data.TryGetProperty("clients", out var clientsEl).ShouldBeTrue(
            "Response should contain a 'clients' field");

        var clients = clientsEl.EnumerateArray().ToList();

        clients.Count.ShouldBeGreaterThan(0, "At least one client should be in department 1");

        // Projected shape must contain exactly the requested fields
        foreach (var c in clients)
        {
            c.TryGetProperty("id",    out _).ShouldBeTrue("id must be present");
            c.TryGetProperty("name",  out _).ShouldBeTrue("name must be present");
            c.TryGetProperty("phone", out _).ShouldBeTrue("phone must be present");
        }

        // The SQL log should contain at least one SELECT for the clients table
        var allSql = string.Join("\n", _factory.SqlLogs);
        allSql.ShouldContain("clients");

        // EF Core + HotChocolate projection should NOT select 'company' or 'email'
        // when they were not requested in the GraphQL query
        allSql.ShouldNotContain("\"company\"");
        allSql.ShouldNotContain("\"email\"");
    }

    [Test]
    public async Task GetClients_ReturnsEmptyArray_WhenFilterMatchesNothing()
    {
        const string query = """
            query {
              clients(where: { departmentId: { eq: 999 } }) {
                id
                name
              }
            }
            """;

        using var doc = await ExecuteGraphQlAsync(query);

        var clients = doc.RootElement
            .GetProperty("data")
            .GetProperty("clients")
            .EnumerateArray()
            .ToList();

        clients.Count.ShouldBe(0, "Expected empty result for non-existent department");
    }

    [Test]
    public async Task GetClients_ReturnsNoErrors_ForValidQuery()
    {
        const string query = """
            query {
              clients {
                id
                name
              }
            }
            """;

        using var doc = await ExecuteGraphQlAsync(query);

        var hasErrors = doc.RootElement.TryGetProperty("errors", out var errors)
                        && errors.GetArrayLength() > 0;

        hasErrors.ShouldBeFalse($"GraphQL response contained errors: {errors}");
    }
}

internal record GraphQlRequest([property: JsonPropertyName("query")] string Query);

[JsonSerializable(typeof(GraphQlRequest))]
internal partial class TestJsonContext : JsonSerializerContext { }
