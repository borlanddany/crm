# GitHub Copilot Instructions — CRM Project

## Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10, C# 13 |
| API | HotChocolate 15.1.12 (GraphQL) |
| ORM | Entity Framework Core 10 + Npgsql |
| Mapping | Mapster 10 + Mapster.EFCore |
| Database | PostgreSQL 18 |
| Cache | Valkey 9 (StackExchange.Redis client) |
| Auth | Keycloak 26 (JWT Bearer, PKCE) |
| Orchestration | .NET Aspire 13.2.1 |
| Frontend | Next.js 16 (App Router), React 19, TypeScript |
| GraphQL client | Apollo Client 4 + `@apollo/client-integration-nextjs` |
| Testing | MSTest 3.7.3 + Testcontainers |

## Backend Architecture (3-layer)

```
Domain/Entities/      ← EF Core entities (DAL)
Application/Models/   ← intermediate models (business layer)
Application/DTOs/     ← HotChocolate output types (API layer)
Application/Interfaces/ ← repository interfaces
Persistence/Repositories/ ← EF Core implementations
Infrastructure/       ← Mapster config, Redis, Keycloak
Api/Schema/           ← Query.cs, Mutation.cs, Input types
```

**Data flow (read):** `Repo.GetAll()` returns `IQueryable<Model>` via `ProjectToType<Model>()` → resolver calls `.ProjectToType<Dto>()` → Mapster composes both into one SQL query.

**Data flow (write):** `Input` → `new Model { ... }` → `model.Adapt<Entity>()` → SaveChanges → `entity.Adapt<Model>()` → `model.Adapt<Dto>()`.

Never map directly Entity → DTO. Always go through the Model layer.

## Repository Pattern

All repos live in `Application/Interfaces/` and `Persistence/Repositories/`:
- `IClientRepository`, `ITicketRepository` — full CRUD
- `IProductRepository`, `IEmployeeRepository`, `IDepartmentRepository` — read-only

Repos return `IQueryable<Model>` (not `IEnumerable`), never expose entities to the API layer.

```csharp
// Correct pattern
public IQueryable<ClientModel> GetAll() =>
    _db.Clients.AsNoTracking().ProjectToType<ClientModel>();
```

## Mapster config

All mappings in `Infrastructure/Mapster/MapsterConfig.cs`:
- `Entity → Model` (for repos)
- `Model → Entity` (for writes, Client + Ticket only)
- `Model → DTO` (for API layer, all 5)

No `Entity → DTO` direct mappings — always two steps.

## HotChocolate GraphQL

Resolvers in `Api/Schema/Query.cs` and `Api/Schema/Mutation.cs` use `[ExtendObjectType]`:

```csharp
[ExtendObjectType(OperationTypeNames.Query)]
public class Query
{
    [Authorize]
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<ClientDto> GetClients([Service] IClientRepository repo) =>
        repo.GetAll().ProjectToType<ClientDto>();
}
```

Always use `[Service]` for DI injection in resolvers. Return `IQueryable` for list endpoints.

## C# Conventions

- 4-space indent
- `var` when type is obvious from right-hand side
- Async methods: always `CancellationToken ct = default` as last parameter
- `using CancellationToken = ...` not needed — use `ct` as name consistently
- Nullable reference types enabled (`<Nullable>enable</Nullable>`)
- No `null!` unless absolutely necessary

## Frontend Architecture

```
frontend/src/
  app/           ← App Router pages (Server Components by default)
  components/    ← shared React components
  lib/
    apollo-client.ts   ← client-side Apollo singleton + createApolloClient()
    apollo-rsc.ts      ← RSC Apollo via registerApolloClient (server-only)
```

For RSC pages that fetch data, use `getApolloServerClient()` from `apollo-rsc.ts`.
For client components, use `getApolloClient()` from `apollo-client.ts`.

Pages with live API calls need: `export const dynamic = "force-dynamic";`

## TypeScript / Frontend Conventions

- 2-space indent, Prettier for formatting
- ESLint with `eslint-config-next`
- Strict TypeScript (`strict: true`)
- Import order: external libs → `@/lib` → `@/components` → relative

## Testing

MSTest 3.7.3 with Testcontainers for integration tests. Pattern:

```csharp
[TestClass]
public class MyIntegrationTest
{
    private static WebApplicationFactory<Program> _factory = null!;

    [ClassInitialize]
    public static async Task InitAsync(TestContext _)
    {
        _factory = new CrmWebApplicationFactory();
        await ((CrmWebApplicationFactory)_factory).InitializeAsync();
    }

    [ClassCleanup]
    public static async Task CleanupAsync()
        => await ((CrmWebApplicationFactory)_factory).DisposeAsync();

    [TestInitialize]
    public async Task SeedAsync() { /* per-test seeding */ }
}
```

Use `Assert.IsTrue(result.Contains(...))` for `IReadOnlyCollection<T>` (not `CollectionAssert.Contains`).

## Aspire AppHost

`aspire/CRM.AppHost/Program.cs` — orchestrates all services. Resources:
- `postgres` (PostgreSQL 18), `valkey` (Valkey 9), `keycloak` (Keycloak 26)
- `otel-collector` (OpenTelemetry Collector)
- `crm-backend` (.NET project), `crm-frontend` (npm app via `AddJavaScriptApp`)

Node.js discovery: `FindNodeBinDir()` in Program.cs resolves fnm/nvm paths if `node` not in PATH (supports fnm symlinks, nvm-windows `NVM_SYMLINK`, nvm Unix `NVM_DIR`).

## Infrastructure

- **Docker Compose** (`infra/docker-compose.yml`): local dev without Aspire
- **Helm chart** (`infra/helm/crm/`): production Kubernetes (ExternalSecrets, HPA, migration Job)
- **OTEL** (`infra/otel/collector-config.yaml`): traces → file, metrics/logs → debug
- **Keycloak** (`infra/keycloak/realm-crm.json`): realm with 3 roles (user/manager/admin), 2 clients

## Project Structure

```
CRM.slnx
├── backend/
│   ├── Api/            CRM.Api.csproj
│   ├── Application/    Models, DTOs, Interfaces
│   ├── Domain/         Entities, Enums
│   ├── Infrastructure/ Mapster, Redis, Keycloak
│   └── Persistence/    AppDbContext, Repositories, Migrations
├── aspire/
│   ├── CRM.AppHost/    Orchestration entry point
│   └── CRM.ServiceDefaults/  OTEL, health checks, resilience
├── frontend/           Next.js 16 app
├── tests/              CRM.Tests.csproj (unit + integration)
└── infra/              docker-compose, Helm, OTEL, Keycloak
```
