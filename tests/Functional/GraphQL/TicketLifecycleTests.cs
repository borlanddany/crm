using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CRM.Tests.Functional.Helpers;

namespace CRM.Tests.Functional.GraphQL;

/// <summary>
/// Functional tests for the ticket lifecycle.
/// Exercises the full createTicket → updateTicketStatus → query pipeline
/// as a black-box HTTP client, asserting observable state after each step.
/// </summary>
public class TicketLifecycleTests
{
    private static FunctionalTestFactory _factory = null!;
    private static HttpClient _client = null!;

    [Before(Class)]
    public static async Task ClassSetup()
    {
        _factory = new FunctionalTestFactory();
        await _factory.InitializeAsync();
        await _factory.SeedDatabaseAsync();
        _client = _factory.CreateClient();
    }

    [After(Class)]
    public static async Task ClassTeardown()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        _factory.Dispose();
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private static async Task<JsonDocument> ExecuteGraphQlAsync(string query, object? variables = null)
    {
        var request = variables is null
            ? new FuncGraphQlRequest(query, null)
#pragma warning disable IL2026, IL3050
            : new FuncGraphQlRequest(query, JsonSerializer.SerializeToElement(variables));
#pragma warning restore IL2026, IL3050

        var payload = JsonSerializer.Serialize(request, FuncJsonContext.Default.FuncGraphQlRequest);
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/graphql", content);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    // ── Tests ──────────────────────────────────────────────────────────────────

    [Test]
    public async Task CreateTicket_ReturnsNewTicketWithOpenStatus()
    {
        const string mutation = """
            mutation CreateTicket($input: CreateTicketInput!) {
              createTicket(input: $input) {
                id
                subject
                status
              }
            }
            """;

        using var doc = await ExecuteGraphQlAsync(mutation, new
        {
            input = new
            {
                clientId    = 1,
                productId   = 1,
                subject     = "Functional test ticket",
                description = "Created by functional test",
            }
        });

        doc.RootElement.TryGetProperty("errors", out var errors).ShouldBeFalse(
            $"createTicket returned errors: {errors}");

        var ticket = doc.RootElement.GetProperty("data").GetProperty("createTicket");
        ticket.GetProperty("id").GetInt32().ShouldBeGreaterThan(0);
        ticket.GetProperty("subject").GetString().ShouldBe("Functional test ticket");
        ticket.GetProperty("status").GetString().ShouldBe("OPEN");
    }

    [Test]
    public async Task UpdateTicketStatus_TransitionsFromOpenToInProgress()
    {
        // Step 1 — create a ticket
        const string createMutation = """
            mutation CreateTicket($input: CreateTicketInput!) {
              createTicket(input: $input) { id }
            }
            """;

        using var createDoc = await ExecuteGraphQlAsync(createMutation, new
        {
            input = new
            {
                clientId    = 1,
                productId   = 1,
                subject     = "Status transition test",
                description = "Will be moved to InProgress",
            }
        });

        var ticketId = createDoc.RootElement
            .GetProperty("data")
            .GetProperty("createTicket")
            .GetProperty("id")
            .GetInt32();

        // Step 2 — update status to InProgress
        const string updateMutation = """
            mutation UpdateStatus($input: UpdateTicketStatusInput!) {
              updateTicketStatus(input: $input) {
                id
                status
              }
            }
            """;

        using var updateDoc = await ExecuteGraphQlAsync(updateMutation, new
        {
            input = new { id = ticketId, status = "IN_PROGRESS" }
        });

        updateDoc.RootElement.TryGetProperty("errors", out var errors).ShouldBeFalse(
            $"updateTicketStatus returned errors: {errors}");

        var updated = updateDoc.RootElement.GetProperty("data").GetProperty("updateTicketStatus");
        updated.GetProperty("id").GetInt32().ShouldBe(ticketId);
        updated.GetProperty("status").GetString().ShouldBe("IN_PROGRESS");
    }

    [Test]
    public async Task QueryTickets_ReturnsNoErrors_AfterSeed()
    {
        const string query = """
            query {
              tickets {
                id
                subject
                status
              }
            }
            """;

        using var doc = await ExecuteGraphQlAsync(query);

        doc.RootElement.TryGetProperty("errors", out var errors).ShouldBeFalse(
            $"tickets query returned errors: {errors}");

        doc.RootElement
            .GetProperty("data")
            .GetProperty("tickets")
            .EnumerateArray()
            .ShouldNotBeEmpty("seed data should include at least one ticket");
    }
}

internal record FuncGraphQlRequest(
    [property: JsonPropertyName("query")]     string         Query,
    [property: JsonPropertyName("variables")] JsonElement?   Variables);

[JsonSerializable(typeof(FuncGraphQlRequest))]
internal partial class FuncJsonContext : JsonSerializerContext { }
