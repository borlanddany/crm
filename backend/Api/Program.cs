using CRM.Infrastructure.Extensions;
using CRM.Infrastructure.Otel;
using CRM.Persistence;
using CRM.Persistence.Diagnostics;
using CRM.Persistence.Repositories;
using CRM.Persistence.SeedData;
using CRM.Application.Interfaces;
using CRM.Application.DTOs;
using CRM.Domain.Enums;
using CRM.Api.Schema.Types;
using HotChocolate.Data.Filters;
using HotChocolate.Data.Sorting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// ── Aspire ServiceDefaults (OTEL, health, service discovery, HTTP resilience) ──
builder.AddServiceDefaults();

// ── Database ───────────────────────────────────────────────────────────────────
builder.Services.AddScoped<SlowQueryInterceptor>();
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var interceptor = serviceProvider.GetRequiredService<SlowQueryInterceptor>();
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
           .UseModel(CRM.Persistence.CompiledModels.AppDbContextModel.Instance)
           .AddInterceptors(interceptor)
           .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())
           .EnableDetailedErrors(builder.Environment.IsDevelopment());
});

// ── Repositories ───────────────────────────────────────────────────────────────
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<ITicketRepository, TicketRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();

// ── Authentication ─────────────────────────────────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Keycloak:Authority"];
        options.Audience = builder.Configuration["Keycloak:Audience"];
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            // Token issuer is the public-facing URL the browser used (localhost:8080),
            // but the backend fetches OIDC metadata via the internal Docker name (keycloak:8080).
            // Both variants must be accepted.
            ValidIssuers =
            [
                builder.Configuration["Keycloak:Authority"]!,                    // http://keycloak:8080/realms/crm
                builder.Configuration["Keycloak:Authority"]!
                    .Replace("keycloak:", "localhost:", StringComparison.Ordinal), // http://localhost:8080/realms/crm
            ],
            ValidateAudience = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ServiceAccount", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("azp", builder.Configuration["Keycloak:ClientId"] ?? "crm-backend"));
});

// ── Infrastructure (Redis, Keycloak) ───────────────────────────────────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ── OpenTelemetry ──────────────────────────────────────────────────────────────
builder.Services.AddOpenTelemetryServices(builder.Configuration);

// ── GraphQL (HotChocolate 16) ──────────────────────────────────────────────────
// AddType<T> with ObjectType subclasses uses the descriptor API (Configure method)
// instead of annotation-based reflection, avoiding MetadataToken in NativeAOT.
//
// NativeAOT requires static compile-time references for all generic type
// instantiations HC creates dynamically via MakeGenericType + Activator.CreateInstance.
// HC creates these for every enum, filter-input, and sort-input type it discovers.
builder.Services
    .AddGraphQLServer()
    .AddType<CRM.Api.Schema.QueryType>()
    .AddType<CRM.Api.Schema.MutationType>()
    // Explicit ObjectType<T> subclasses — NativeAOT requires static generic instantiations
    .AddType<ClientType>()
    .AddType<SupportTicketType>()
    .AddType<ProductType>()
    .AddType<EmployeeType>()
    .AddType<DepartmentType>()
    // Enum — output type + filter operations for TicketStatus (only domain enum)
    .AddType<EnumType<TicketStatus>>()
    .AddType<EnumOperationFilterInputType<TicketStatus>>()
    // Filter input types — one per queryable DTO (UseFiltering creates these via MakeGenericType)
    .AddType<FilterInputType<ClientDto>>()
    .AddType<FilterInputType<ProductDto>>()
    .AddType<FilterInputType<SupportTicketDto>>()
    .AddType<FilterInputType<EmployeeDto>>()
    .AddType<FilterInputType<DepartmentDto>>()
    // Sort input types — one per queryable DTO (UseSorting creates these via MakeGenericType)
    .AddType<SortInputType<ClientDto>>()
    .AddType<SortInputType<ProductDto>>()
    .AddType<SortInputType<SupportTicketDto>>()
    .AddType<SortInputType<EmployeeDto>>()
    .AddType<SortInputType<DepartmentDto>>()
    .AddFiltering()
    .AddSorting()
    .AddAuthorization();

// ── Health checks (Aspire adds /health and /alive via ServiceDefaults) ────────
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

var app = builder.Build();

// ── Development: seed ─────────────────────────────────────────────────────────
// Migrations: applied by db-migrator Aspire resource (dev) / migration bundle (Docker).
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DataSeeder.SeedAsync(db);
}

app.UseAuthentication();
app.UseAuthorization();

// ── Dev-only: Nitro IDE auto-auth via custom service worker ───────────────────
if (app.Environment.IsDevelopment())
{
    // Overrides Nitro's bundled SW — browser always fetches SW scripts from network,
    // bypassing the active SW cache, so this takes effect on every page reload.
    // On activate: clears all caches (purges stale Keycloak tokens from prior restarts).
    // On fetch: intercepts POST /graphql and injects a fresh Bearer token.
    // On 401: invalidates cached token, fetches fresh one, retries once.
    const string sw = """
        let _tok=null,_ts=0;
        async function getToken(){
          if(_tok&&Date.now()-_ts<25200000)return _tok;
          try{const r=await fetch('/graphql/nitro-token',{cache:'no-store'});
              if(r.ok){const j=await r.json();_tok=j.token;_ts=Date.now();}}catch(_){}
          return _tok;
        }
        self.addEventListener('install',()=>self.skipWaiting());
        self.addEventListener('activate',e=>e.waitUntil(
          caches.keys().then(ks=>Promise.all(ks.map(k=>caches.delete(k)))).then(()=>clients.claim())
        ));
        self.addEventListener('fetch',event=>{
          const req=event.request;
          if(req.method!=='POST')return;
          try{if(new URL(req.url).pathname!=='/graphql')return;}catch(_){return;}
          event.respondWith((async()=>{
            const auth=await getToken();
            const h=new Headers(req.headers);
            if(auth)h.set('Authorization',auth);
            const body=await req.clone().arrayBuffer();
            const go=()=>fetch(new Request(req.url,{method:'POST',headers:h,body,credentials:req.credentials}));
            let res=await go();
            if(res.status===401){_tok=null;const a2=await getToken();if(a2)h.set('Authorization',a2);res=await go();}
            return res;
          })());
        });
        """;

    app.MapGet("/graphql/service-worker.js", () =>
        Results.Content(sw, "application/javascript"));

    app.MapGet("/graphql/nitro-token", async (IConfiguration config, ILogger<Program> logger) =>
    {
        var token = await FetchNitroTokenAsync(config, logger);
        return Results.Ok(new { token = token is not null ? $"Bearer {token}" : null });
    });

    // Overrides HC's cached bcp-config.json — registered before MapGraphQL so it wins.
    app.MapGet("/graphql/bcp-config.json", async (IConfiguration config, ILogger<Program> logger) =>
    {
        var token = await FetchNitroTokenAsync(config, logger);
        var cfg = new Dictionary<string, object?>
        {
            ["useBrowserUrlAsEndpoint"] = false,
            ["endpoint"] = "/graphql",
            ["useGet"] = false,
        };
        if (token is not null)
            cfg["httpHeaders"] = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" };
        return Results.Json(cfg);
    });
}

// ── Internal REST: cache management (ServiceAccount only) ─────────────────────
app.MapPost("/internal/cache/permissions/flush", async (
    [FromQuery] string? userId,
    IPermissionService permissionService,
    ILogger<Program> logger) =>
{
    logger.LogInformation("Permission cache flush requested for userId={UserId}", userId ?? "*");
    await permissionService.FlushPermissionsCacheAsync(userId);
    return Results.Ok(new { flushed = true, target = userId ?? "all", timestamp = DateTimeOffset.UtcNow });
}).RequireAuthorization("ServiceAccount");

app.MapGraphQL().WithOptions(o =>
{
    o.UseBrowserUrlAsGraphQLEndpoint = false;
    o.GraphQLEndpoint = "/graphql";
});
app.MapDefaultEndpoints();  // maps /health and /alive (Aspire ServiceDefaults)

app.Run();

// Required for WebApplicationFactory<Program> in integration tests
public partial class Program { }

static async Task<string?> FetchNitroTokenAsync(IConfiguration config, ILogger logger)
{
    var baseUrl      = config["Keycloak:BaseUrl"]!;
    var realm        = config["Keycloak:Realm"]!;
    var clientId     = config["Keycloak:ClientId"]!;
    var clientSecret = config["Keycloak:ClientSecret"]!;
    try
    {
        using var http = new HttpClient();
        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"]    = "client_credentials",
            ["client_id"]     = clientId,
            ["client_secret"] = clientSecret,
        });
        using var resp = await http.PostAsync(
            $"{baseUrl}/realms/{realm}/protocol/openid-connect/token", body);
        if (!resp.IsSuccessStatusCode) return null;
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("access_token", out var t) ? t.GetString() : null;
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Nitro token fetch failed");
        return null;
    }
}
