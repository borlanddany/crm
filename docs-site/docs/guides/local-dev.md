---
sidebar_position: 1
title: Local Development
---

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

## Option A — .NET Aspire (recommended)

Aspire orchestrates all services and opens a live dashboard. No workload installation needed — Aspire is delivered via NuGet SDK.

```bash
dotnet run --project aspire/CRM.AppHost
```

The **Aspire Dashboard** opens at **http://localhost:15888** and provides live structured logs, distributed traces and metrics, resource state, and one-click navigation to Banana Cake Pop and Keycloak.

| Service | URL |
|---------|-----|
| Aspire Dashboard | http://localhost:15888 |
| Backend GraphQL | http://localhost:5000/graphql |
| Frontend | http://localhost:3000 |
| Keycloak | http://localhost:8080 |
| OTEL HTTP | http://localhost:4318 |

> PostgreSQL 18 and Valkey 9 are started as containers by Aspire.

---

## Option B — Docker Compose

```bash
cd infra
docker-compose up -d postgres valkey keycloak otel-collector
```

Wait for Keycloak (~30 s):

```bash
docker-compose logs -f keycloak
# Look for "Listening on: http://0.0.0.0:8080"
```

Keycloak admin: http://localhost:8080 (admin / admin). The `crm` realm is imported automatically from `infra/keycloak/realm-crm.json`.

---

## Backend (.NET 10)

```bash
dotnet run --project backend/Api
```

The API starts on http://localhost:5000. On first run it applies EF migrations and seeds 20 clients, 50 tickets, etc.

### Authenticated GraphQL requests

Obtain a token, then paste it in Banana Cake Pop under **Authorization → Bearer**:

```bash
curl -s -X POST http://localhost:8080/realms/crm/protocol/openid-connect/token \
  -d "grant_type=password" \
  -d "client_id=crm-frontend" \
  -d "username=admin1" \
  -d "password=Password1!" \
  | jq -r .access_token
```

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

## Frontend (Next.js 16)

```bash
cd frontend
npm install
cp .env.local.example .env.local
npm run dev        # http://localhost:3000
npm run storybook  # http://localhost:6006
```

---

## Running tests

TUnit uses Microsoft Testing Platform — run as an executable rather than via `dotnet test`:

```bash
# All tests (requires Docker for Testcontainers)
dotnet run --project tests/CRM.Tests.csproj

# Unit tests only (no Docker needed)
dotnet run --project tests/CRM.Tests.csproj -- --filter Unit
```

---

## Running benchmarks

```bash
dotnet run --project tests/CRM.Benchmarks -c Release
```

To run a specific benchmark class or filter by name:

```bash
# List all 34 benchmarks
dotnet run --project tests/CRM.Benchmarks -c Release -- --list Flat

# Run a single class
dotnet run --project tests/CRM.Benchmarks -c Release -- --filter '*Repository*'
```

| Class | Benchmarks |
|-------|-----------|
| MappingBenchmarks | 8 — Mapperly `ToModel`/`ToEntity`/`ToDto` for all 5 entity types |
| ProjectionBenchmarks | 7 — `IQueryable.ProjectTo*()` over 20–1000 items, all 5 types |
| SerializationBenchmarks | 4 — STJ source-gen vs reflection for `List<string>` |
| PermissionBenchmarks | 4 — cache hit/miss, flush single user, flush all |
| RepositoryBenchmarks | 10 — `GetAll` + `GetByIdAsync` × 5 repos (EF Core InMemory) |

---

## Default users

| Username | Password | Role |
|----------|----------|------|
| admin1 | Password1! | role:admin |
| manager1 | Password1! | role:manager |
| user1 | Password1! | role:user |

---

## Service URLs

| Service | URL |
|---------|-----|
| Frontend | http://localhost:3000 |
| Backend GraphQL | http://localhost:5000/graphql |
| Keycloak | http://localhost:8080 |
| Adminer | http://localhost:8081 |
| OTEL gRPC | localhost:4317 |
| OTEL HTTP | localhost:4318 |

---

## Useful commands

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
