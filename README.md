# CRM Platform

A full-stack CRM application built with Next.js 16, .NET 10, HotChocolate 15 (GraphQL), PostgreSQL 18, Valkey 9, and Keycloak 26. The backend ships as a **Native AOT** binary.

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Frontend | Next.js 16 (App Router), React 19.2.4, TypeScript, Apollo Client 4.1.6, Storybook 10 |
| Backend | .NET 10, HotChocolate 15.1.16, EF Core 10 + Npgsql, Mapperly, StackExchange.Redis |
| Auth | Keycloak 26 (PKCE / OIDC) |
| Infra | Docker Compose, .NET Aspire AppHost SDK 13.2.1, OTEL Collector, PostgreSQL 18, Valkey 9, Helm |

## Domain

- **Client** — end-customer records linked to a department
- **Product** — products owned by clients
- **SupportTicket** — tickets linking clients to products with lifecycle status
- **Employee** — internal staff with department and role
- **Department** — organisational unit grouping employees and clients

## Quick Start

### Prerequisites
- Docker Desktop (or Docker Engine + Compose plugin)
- Node.js 24+
- .NET 10 SDK

### Run everything with .NET Aspire (recommended)

.NET Aspire orchestrates all services—PostgreSQL 18, Valkey 9, Keycloak, OTEL Collector, backend and frontend—with a dashboard at http://localhost:15888.

```bash
dotnet run --project aspire/CRM.AppHost
```

The Aspire dashboard opens automatically in your browser and shows:
- Live logs, traces and metrics for every service
- Resource health and environment variables
- Direct links to each service (GraphQL, Keycloak, pgAdmin, RedisInsight)

### Run everything with Docker Compose

```bash
cd infra
docker-compose up -d
```

| Service | URL |
|---------|-----|
| Frontend | http://localhost:3000 |
| GraphQL API / Banana Cake Pop | http://localhost:5000/graphql |
| Keycloak | http://localhost:8080 (admin / admin) |
| PostgreSQL | localhost:5432 |
| Valkey | localhost:6379 |
| OTEL Collector gRPC | localhost:4317 |
| OTEL Collector HTTP | localhost:4318 |
| Adminer | http://localhost:8081 |

### Default application users

| Username | Password | Role |
|----------|----------|------|
| admin1 | Password1! | role:admin |
| manager1 | Password1! | role:manager |
| user1 | Password1! | role:user |

### Frontend development

```bash
cd frontend
npm install
cp .env.local.example .env.local
npm run dev
```

### Storybook

```bash
cd frontend
npm run storybook
```

### Backend development

```bash
dotnet run --project backend/Api
```

### Run tests

TUnit uses Microsoft Testing Platform — run as an executable, not via `dotnet test`:

```bash
# All tests (requires Docker for Testcontainers)
dotnet run --project tests/CRM.Tests.csproj

# Unit tests only (no Docker needed)
dotnet run --project tests/CRM.Tests.csproj -- --filter Unit
```

> Integration tests start Testcontainers (PostgreSQL + Valkey) automatically.

### Run benchmarks

```bash
dotnet run --project tests/CRM.Benchmarks -c Release
```

34 benchmarks covering Mapperly mappings, IQueryable projections, STJ source-gen serialization, permission cache, and EF Core repository queries — all 5 entity types.

## CI / CD

- `.github/workflows/build-and-test.yml` — runs on every push / PR
- `.github/workflows/publish-images.yml` — builds and pushes Docker images on `main`
- `.github/workflows/deploy.yml` — deploys to Kubernetes via Helm on tag push

## Project Structure

```
crm/
├── aspire/
│   ├── CRM.AppHost/          # Aspire orchestration entry point
│   └── CRM.ServiceDefaults/  # Shared OTEL, health-check, resilience config
├── frontend/         # Next.js 16 App Router
├── backend/          # .NET 10 solution
│   ├── Domain/
│   ├── Application/
│   ├── Persistence/
│   ├── Infrastructure/
│   └── Api/
├── tests/            # TUnit + Testcontainers + BenchmarkDotNet
├── infra/
│   ├── docker-compose.yml
│   ├── otel/
│   ├── keycloak/
│   └── helm/
├── docs-site/        # Docusaurus documentation site
└── docs/
    ├── schema.graphql
    ├── examples.graphql
    ├── LOCAL_DEV.md
    └── DEPLOY.md
```
