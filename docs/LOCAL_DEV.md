# Local Development Guide

## Prerequisites

| Tool | Minimum version |
|------|----------------|
| Docker Desktop | 4.x |
| Node.js | 24 |
| .NET SDK | 10.0 |
| Git | 2.x |

```bash
git clone https://github.com/your-org/crm.git
cd crm
```

---

## 1. Option A — Start everything via .NET Aspire (recommended)

Aspire orchestrates all services locally and exposes a live dashboard. No workload installation needed — Aspire is pulled via NuGet SDK on first build.

```bash
dotnet run --project aspire/CRM.AppHost
```

The **Aspire Dashboard** opens at **http://localhost:15888** and provides:
- Live structured logs, distributed traces and metrics for every service
- Resource state and environment variables
- One-click navigation to Banana Cake Pop, pgAdmin, Keycloak

Services started by Aspire:

| Service | URL |
|---------|-----|
| Aspire Dashboard | http://localhost:15888 |
| Backend GraphQL | http://localhost:5000/graphql |
| Frontend | http://localhost:3000 |
| Keycloak | http://localhost:8080 |
| pgAdmin | assigned dynamically (shown in dashboard) |
| OTEL HTTP | http://localhost:4318 |

> **PostgreSQL 18** and **Valkey 9** are started as containers by Aspire.

---

## 2. Option B — Start infrastructure with Docker Compose

```bash
cd infra
docker-compose up -d postgres valkey keycloak otel-collector
```

Wait for Keycloak to be ready (~30 s):

```bash
docker-compose logs -f keycloak
# Look for "Listening on: http://0.0.0.0:8080"
```

Keycloak admin console: http://localhost:8080 (admin / admin)
The `crm` realm is imported automatically from `infra/keycloak/realm-crm.json`.

---

## 3. Backend (.NET 10)

```bash
dotnet run --project backend/Api
```

The API starts on http://localhost:5000.
On first run it seeds 20 clients, 50 tickets, etc. Migrations run automatically via `dotnet ef database update` on first `dotnet run` (not via `MigrateAsync` — the AOT binary uses the EF migration bundle in Docker).

### Banana Cake Pop (GraphQL IDE)

Open http://localhost:5000/graphql in your browser.

To run authenticated queries, obtain a token first:

```bash
curl -s -X POST http://localhost:8080/realms/crm/protocol/openid-connect/token \
  -d "grant_type=password" \
  -d "client_id=crm-frontend" \
  -d "username=admin1" \
  -d "password=Password1!" \
  | jq -r .access_token
```

Paste the token in BCP under "Authorization → Bearer".

### EF Core migrations

```bash
# Add a new migration
dotnet ef migrations add <MigrationName> \
  --project backend/Persistence --startup-project backend/Api

# Apply migrations to local DB
dotnet ef database update \
  --project backend/Persistence --startup-project backend/Api
```

---

## 4. Frontend (Next.js 16)

```bash
cd frontend
npm install
cp .env.local.example .env.local
npm run dev
```

The frontend starts on http://localhost:3000 and redirects to `/clients`.

### Storybook

```bash
npm run storybook   # opens http://localhost:6006
```

---

## 5. Running tests

TUnit uses Microsoft Testing Platform — run as an executable rather than via `dotnet test`:

```bash
# All tests (requires Docker for Testcontainers)
dotnet run --project tests/CRM.Tests.csproj

# Unit tests only (no Docker needed)
dotnet run --project tests/CRM.Tests.csproj -- --filter Unit
```

Integration tests spin up Testcontainers (PostgreSQL 18 + Valkey 9) automatically.

---

## 6. Running benchmarks

```bash
dotnet run --project tests/CRM.Benchmarks -c Release
```

34 benchmarks across four classes:

| Class | Benchmarks |
|-------|-----------|
| MappingBenchmarks | 8 — Mapperly `ToModel`/`ToEntity`/`ToDto` for all 5 entity types |
| ProjectionBenchmarks | 7 — `IQueryable.ProjectTo*()` over 20–1000 items, all 5 types |
| SerializationBenchmarks | 4 — STJ source-gen vs reflection for `List<string>` |
| PermissionBenchmarks | 4 — cache hit/miss, flush single user, flush all |
| RepositoryBenchmarks | 10 — `GetAll` + `GetByIdAsync` × 5 repos (EF Core InMemory) |

To run a single class:

```bash
dotnet run --project tests/CRM.Benchmarks -c Release -- --filter '*Mapping*'
```

---

## 7. Default users

| Username | Password | Role |
|----------|----------|------|
| admin1 | Password1! | role:admin |
| manager1 | Password1! | role:manager |
| user1 | Password1! | role:user |

---

## 8. Service URLs

| Service | URL |
|---------|-----|
| Frontend | http://localhost:3000 |
| Backend GraphQL | http://localhost:5000/graphql |
| Keycloak | http://localhost:8080 |
| Adminer | http://localhost:8081 |
| OTEL gRPC | localhost:4317 |
| OTEL HTTP | localhost:4318 |

---

## 9. Useful commands

```bash
# Tail backend logs
docker-compose -f infra/docker-compose.yml logs -f backend

# Reset the database
dotnet ef database drop --project backend/Persistence --startup-project backend/Api
dotnet ef database update --project backend/Persistence --startup-project backend/Api

# Flush permission cache for a user
curl -X POST "http://localhost:5000/internal/cache/permissions/flush?userId=<id>" \
  -H "Authorization: Bearer <service-account-token>"

# Flush entire permission cache
curl -X POST "http://localhost:5000/internal/cache/permissions/flush" \
  -H "Authorization: Bearer <service-account-token>"
```
