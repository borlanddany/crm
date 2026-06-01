---
sidebar_position: 3
title: Native AOT
---

# Native AOT

The CRM backend is published as a **Native AOT** binary — all code is compiled to native machine code at build time with no JIT warmup at runtime.

## AOT compatibility strategy

Every project in the solution carries an AOT-compatibility designation:

| Project | Setting | Meaning |
|---------|---------|---------|
| `CRM.Api` | `<PublishAot>true</PublishAot>` | Compiles to a native binary on `dotnet publish` |
| `CRM.Domain`, `CRM.Application`, `CRM.Infrastructure`, `CRM.Persistence` | `<IsAotCompatible>true</IsAotCompatible>` | Enables trim/AOT analyzer; no reflection allowed in our code |
| `CRM.Tests` | `<IsAotCompatible>true</IsAotCompatible>` | AOT analysis at compile time; `PublishAot` not used — see note below |
| `CRM.Benchmarks` | — | BenchmarkDotNet requires reflection at runtime; cannot be AOT-published |

> **Why `IsAotCompatible` and not `PublishAot` for tests?**  
> `PublishAot` sets `JsonSerializerIsReflectionEnabledByDefault=false` in the generated `runtimeconfig.json`. This disables reflection-based STJ globally, including inside `WebApplicationFactory<Program>` and HotChocolate's schema builder — both of which activate their AOT code paths only in a *real* NativeAOT publish, not in JIT mode. Tests use `IsAotCompatible` to get compile-time AOT analysis without breaking the test runner.

---

## What changed for AOT compatibility

### 1. JSON serialization — STJ source generation

Reflection-based `JsonSerializer` calls are replaced with a source-generated context:

```csharp title="backend/Infrastructure/Json/CrmJsonContext.cs"
[JsonSerializable(typeof(List<string>))]
[JsonSourceGenerationOptions(WriteIndented = false)]
public partial class CrmJsonContext : JsonSerializerContext { }
```

Usage in `PermissionService`:

```csharp
var serialized = JsonSerializer.Serialize(permissions, CrmJsonContext.Default.ListString);
var permissions = JsonSerializer.Deserialize(_json, CrmJsonContext.Default.ListString);
```

Integration test GraphQL payloads also use source-gen (anonymous types replaced with a named record):

```csharp
private record GraphQlRequest([property: JsonPropertyName("query")] string Query);

[JsonSerializable(typeof(GraphQlRequest))]
internal partial class TestJsonContext : JsonSerializerContext { }
```

### 2. Object mapping — Mapperly

Mapster (reflection-based) was replaced with **Mapperly**, which generates plain C# mapping methods at compile time:

```csharp
// Generated at compile time — no reflection, no expression trees
public static ClientModel ToModel(this Client entity) =>
    new() { Id = entity.Id, Name = entity.Name, ... };
```

### 3. Configuration binding — explicit properties

`services.Configure<T>(IConfiguration)` uses reflection to bind options objects. Replaced with an explicit lambda:

```csharp title="backend/Infrastructure/Extensions/ServiceCollectionExtensions.cs"
// Reflection-based (IL2026 / IL3050) — removed
// services.Configure<KeycloakSettings>(configuration.GetSection("Keycloak"));

// AOT-clean: each property read by key
services.Configure<KeycloakSettings>(opts =>
{
    var sec = configuration.GetSection("Keycloak");
    opts.BaseUrl      = sec["BaseUrl"]      ?? "http://localhost:8080";
    opts.Realm        = sec["Realm"]        ?? "crm";
    opts.ClientId     = sec["ClientId"]     ?? "crm-backend";
    opts.ClientSecret = sec["ClientSecret"] ?? string.Empty;
    opts.AdminRealm   = sec["AdminRealm"]   ?? "master";
});
```

### 4. Permission cache — `IPermissionCache` abstraction

`PermissionService` originally depended directly on `IConnectionMultiplexer` (StackExchange.Redis). For AOT-safe unit testing this was refactored behind a thin interface:

```csharp title="backend/Application/Interfaces/IPermissionCache.cs"
public interface IPermissionCache
{
    Task<string?> GetAsync(string key, CancellationToken ct = default);
    Task SetAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
    Task DeleteByPatternAsync(string pattern, CancellationToken ct = default);
}
```

Production implementation (`RedisPermissionCache`) wraps StackExchange.Redis. Unit tests use `InMemoryPermissionCache` — a hand-written fake with zero reflection, replacing Moq (which uses `System.Reflection.Emit`).

### 5. Test framework — TUnit

MSTest uses reflection for test discovery. **TUnit 1.41.0** uses Roslyn source generators, making it fully AOT-safe. Run command:

```bash
dotnet run --project tests/CRM.Tests.csproj
```

### 6. EF Core — suppressed warnings

EF Core's `DbContext(DbContextOptions)` constructor is annotated `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`. This is an EF Core framework limitation; the compiled model in `Persistence/CompiledModels/` mitigates the runtime risk. Warnings are suppressed at the call site:

```csharp title="backend/Persistence/AppDbContext.cs"
#pragma warning disable IL2026, IL3050
public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
#pragma warning restore IL2026, IL3050
```

Similarly, `EnsureCreatedAsync()` in integration tests (schema creation without migrations):

```csharp title="tests/Integration/Helpers/TestWebApplicationFactory.cs"
#pragma warning disable IL3050
await db.Database.EnsureCreatedAsync();
#pragma warning restore IL3050
```

### 7. EF Core migrations — migration bundle

`MigrateAsync()` uses dynamic code to instantiate migration classes and cannot run inside the NativeAOT binary. Instead, an **EF migration bundle** (`efbundle`) is built as a self-contained NativeAOT executable (migration classes are statically known at bundle build time) and run before the app starts.

```dockerfile title="backend/Dockerfile (excerpt)"
RUN dotnet ef migrations bundle \
    --project backend/Persistence/CRM.Persistence.csproj \
    --startup-project backend/Api/CRM.Api.csproj \
    --output /app/efbundle \
    --self-contained
```

The Docker entrypoint script applies migrations and then starts the NativeAOT binary:

```sh
#!/bin/sh
/app/efbundle        # apply pending EF migrations
exec /app/CRM.Api    # start NativeAOT binary
```

`AppDbContextFactory` (`IDesignTimeDbContextFactory<AppDbContext>`) in the `Persistence` project gives the bundle a direct way to create the `DbContext` from `ConnectionStrings__DefaultConnection` without building the full application host.

---

## Build commands

### Publish AOT binary

```bash
dotnet publish backend/Api/CRM.Api.csproj \
  -c Release \
  -r linux-x64 \
  --self-contained true \
  -o out/
```

The `-p:PublishAot=true` flag is already set in `CRM.Api.csproj`.

### Run in Docker

```dockerfile
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS final
COPY --from=build /app/out/CRM.Api .
ENTRYPOINT ["./CRM.Api"]
```

---

## Known limitations

| Feature | Status |
|---------|--------|
| EF Core migrations | Applied by `efbundle` (self-contained EF migration bundle) before the app starts — `MigrateAsync()` is not called inside the AOT binary |
| Dynamic LINQ | Not supported — use Mapperly `IQueryable` projections instead |
| `[JsonDerivedType]` polymorphism | Requires explicit type registration in `CrmJsonContext` |
| BenchmarkDotNet AOT publish | BDN uses `System.Reflection.Emit` internally; benchmarks run under JIT only |

---

## Benchmarks

The `CRM.Benchmarks` project quantifies the AOT-friendly patterns across all system layers:

```bash
dotnet run --project tests/CRM.Benchmarks -c Release

# List all 34 benchmarks
dotnet run --project tests/CRM.Benchmarks -c Release -- --list Flat

# Run a single class
dotnet run --project tests/CRM.Benchmarks -c Release -- --filter '*Permission*'
```

| Class | Count | What it measures |
|-------|-------|-----------------|
| `MappingBenchmarks` | 8 | Mapperly `ToModel` / `ToEntity` / `ToDto` for all 5 entity types |
| `ProjectionBenchmarks` | 7 | `IQueryable.ProjectTo*()` over 20–1000 rows, all 5 entity types |
| `SerializationBenchmarks` | 4 | STJ source-gen vs reflection for `List<string>` (baseline = reflection) |
| `PermissionBenchmarks` | 4 | Cache hit / cache miss / flush single user / flush all |
| `RepositoryBenchmarks` | 10 | `GetAll` + `GetByIdAsync` × 5 repos over EF Core InMemory |
