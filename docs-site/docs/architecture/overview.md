---
sidebar_position: 1
title: Overview
---

# Architecture Overview

The CRM backend follows a strict **three-layer architecture** separated into dedicated .NET projects.

## Layer diagram

```mermaid
graph TD
    FE["Next.js 16 Frontend"]
    GQL["CRM.Api\n(HotChocolate 15)"]
    APP["CRM.Application\n(Models · DTOs · Interfaces · Mapperly)"]
    INF["CRM.Infrastructure\n(PermissionService · CrmJsonContext · Valkey)"]
    PER["CRM.Persistence\n(EF Core 10 Repositories)"]
    DB[("PostgreSQL 18")]
    KC["Keycloak 26"]
    VK["Valkey 9"]

    FE -->|"GraphQL + JWT"| GQL
    GQL --> APP
    APP --> INF
    APP --> PER
    PER --> DB
    INF -->|"permission cache"| VK
    GQL -->|"JWT validation"| KC
```

## Layer responsibilities

| Layer | Project | Responsibility |
|-------|---------|----------------|
| **Domain** | `CRM.Domain` | Entity classes (EF Core models), no business logic |
| **Application** | `CRM.Application` | Models, DTOs, repository interfaces, Mapperly mappers |
| **Infrastructure** | `CRM.Infrastructure` | Keycloak permission fetch, STJ source-gen (`CrmJsonContext`), Valkey cache |
| **Persistence** | `CRM.Persistence` | EF Core DbContext, repository implementations, migrations |
| **API** | `CRM.Api` | HotChocolate resolvers, DI registration, JWT middleware, health endpoints |

## Data flow

### Read path

```mermaid
sequenceDiagram
    participant C as Client
    participant R as Resolver (Api)
    participant Repo as Repository (Persistence)
    participant DB as PostgreSQL

    C->>R: GraphQL query
    R->>Repo: GetAll() → IQueryable<Model>
    Note over Repo,DB: ProjectToClientModels() composes<br/>into a single SQL SELECT
    Repo->>DB: SQL (only requested columns)
    DB-->>Repo: rows
    Repo-->>R: IQueryable<Model>
    R-->>C: [ClientDto] (projected via HotChocolate)
```

### Write path

```mermaid
sequenceDiagram
    participant C as Client
    participant R as Resolver (Api)
    participant Repo as Repository (Persistence)
    participant DB as PostgreSQL

    C->>R: GraphQL mutation (CreateTicketInput)
    R->>Repo: CreateAsync(model)
    Note over R,Repo: Input → new Model → ToEntity() → DB<br/>DB → ToModel() → ToDto()
    Repo->>DB: INSERT
    DB-->>Repo: entity with generated id
    Repo-->>R: SupportTicketDto
    R-->>C: SupportTicket
```

## Service interactions

| Service | How used |
|---------|----------|
| **Valkey 9** | Permission list cache (30 min TTL, `perm:user:{userId}` key) |
| **Keycloak 26** | JWT issuer; realm `crm`; permission attributes in token |
| **PostgreSQL 18** | Primary data store via EF Core 10 |
| **.NET Aspire** | Local orchestration, OTLP traces/metrics, dashboard |
