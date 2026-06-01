---
slug: /
sidebar_position: 1
title: Introduction
---

# CRM Platform

A full-stack CRM built on **.NET 10**, **HotChocolate 15** (GraphQL), **Next.js 16**, **PostgreSQL 18**, and **Keycloak 26** — shipped as a Native AOT binary with Kubernetes support via .NET Aspire.

## Quick links

| Topic | Doc |
|-------|-----|
| Architecture overview | [Architecture → Overview](./architecture/overview) |
| Tech stack & versions | [Architecture → Tech Stack](./architecture/tech-stack) |
| Native AOT details | [Architecture → AOT](./architecture/aot) |
| GraphQL endpoint & auth | [GraphQL API → Overview](./api/overview) |
| All queries with examples | [GraphQL API → Queries](./api/queries) |
| All mutations with examples | [GraphQL API → Mutations](./api/mutations) |
| Local development | [Guides → Local Dev](./guides/local-dev) |
| CI/CD & Kubernetes | [Guides → Deployment](./guides/deployment) |
| Role model & permissions | [Security → Permissions](./security/permissions) |
| Keycloak configuration | [Security → Keycloak](./security/keycloak) |

## Repository structure

```
crm/
├── aspire/          # .NET Aspire AppHost + ServiceDefaults
├── backend/         # Domain · Application · Infrastructure · Persistence · Api
├── docs-site/       # This documentation (Docusaurus)
├── docs/            # Raw schema, examples, and legacy guides
├── frontend/        # Next.js 16 + Apollo Client 4
├── infra/           # Docker Compose, Helm chart, Keycloak realm
└── tests/           # TUnit + Testcontainers + BenchmarkDotNet
```
