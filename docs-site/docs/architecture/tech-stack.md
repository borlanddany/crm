---
sidebar_position: 2
title: Tech Stack
---

# Tech Stack

## Core versions

| Component | Version | Notes |
|-----------|---------|-------|
| .NET SDK | **10.0** | Target framework `net10.0` |
| ASP.NET Core | **10.0** | API host |
| HotChocolate | **15.1.16** | GraphQL server |
| Entity Framework Core | **10.0** | ORM + migrations |
| PostgreSQL | **18** | `postgres:18` Docker image |
| Valkey | **9.0** | Redis-compatible cache, `valkey/valkey:9.0-alpine` |
| Keycloak | **26** | Identity provider |
| Next.js | **16** | React frontend |
| Apollo Client | **4.1.6** | GraphQL client (RSC + Next.js integration) |

## .NET packages

| Package | Version | Role |
|---------|---------|------|
| Mapperly | 4.3.1 | Compile-time mapping (no reflection) |
| StackExchange.Redis | 2.12.x | Valkey / Redis client |
| Serilog | — | Structured logging |
| OpenTelemetry | 1.15 | Traces + metrics via OTLP |
| Aspire.Hosting.Valkey | 13.2.1 | Aspire Valkey resource |

## Testing

| Package | Version | Role |
|---------|---------|------|
| TUnit | **1.41.0** | AOT-compatible test framework (MTP runner, source-gen discovery) |
| FluentAssertions | 8.9.0 | Fluent assertion DSL |
| Testcontainers.PostgreSql | 4.11.0 | Real PostgreSQL in Docker for integration tests |
| Testcontainers.Redis | 4.11.0 | Real Valkey in Docker for integration tests |
| BenchmarkDotNet | **0.15.8** | 34 microbenchmarks across mapping, projection, serialization, permissions, and EF Core repos (all 5 entity types) |

> No mocking framework is used. Integration and unit test fakes are hand-written AOT-safe classes (`InMemoryPermissionCache`, `FakeKeycloakAdminClient`) located in `tests/Unit/Fakes/`.

## Frontend

| Package | Version | Notes |
|---------|---------|-------|
| React | **19.2.4** | |
| Next.js | **16** | App Router |
| @apollo/client | **4.1.6** | |
| @apollo/client-integration-nextjs | 0.14.4 | RSC streaming support |
| Storybook | 10.3.3 | Component playground |

## Infrastructure

| Tool | Version | Notes |
|------|---------|-------|
| .NET Aspire AppHost SDK | 13.2.1 | NuGet SDK (not dotnet workload) — included in `CRM.AppHost.csproj` |
| Aspire CLI | 13.2.1 | `dotnet tool` for `aspire publish` |
| Helm | 3.x | Kubernetes chart in `infra/helm/crm/` |
| External Secrets Operator | latest | Secret management in k8s |
