---
sidebar_position: 1
title: Overview
---

# GraphQL API Overview

## Endpoint

| Environment | URL |
|-------------|-----|
| Local (Aspire) | `http://localhost:5000/graphql` |
| Local (manual) | `http://localhost:5000/graphql` |
| Production | `https://<your-domain>/graphql` |

Open the endpoint in a browser to access **Banana Cake Pop** — the built-in GraphQL IDE.

## Authentication

All queries require a **JWT Bearer token** issued by Keycloak.

```http
Authorization: Bearer <access_token>
```

### Obtain a token

```bash
curl -s -X POST http://localhost:8080/realms/crm/protocol/openid-connect/token \
  -d "grant_type=password" \
  -d "client_id=crm-frontend" \
  -d "username=admin1" \
  -d "password=Password1!" \
  | jq -r .access_token
```

## Capabilities

HotChocolate 15 enables three middleware stacks on every query:

| Middleware | Behaviour |
|-----------|-----------|
| **Projection** | Only requested fields are included in the SQL `SELECT` |
| **Filtering** | `where:` argument with typed filter inputs per entity |
| **Sorting** | `order:` argument with multi-column sort support |

## REST endpoints

Two REST endpoints exist alongside the GraphQL API:

| Method | Path | Description |
|--------|------|-------------|
| `GET` | `/health` | Liveness / readiness probe |
| `POST` | `/internal/cache/permissions/flush?userId=<id>` | Flush permission cache for one user |
| `POST` | `/internal/cache/permissions/flush` | Flush all permission caches |

The internal endpoints require a service-account Bearer token.

## Error shape

GraphQL errors follow the standard `errors` array:

```json
{
  "errors": [
    {
      "message": "The current user is not authorized to access this resource.",
      "locations": [{"line": 2, "column": 3}],
      "path": ["clients"],
      "extensions": {"code": "AUTH_NOT_AUTHORIZED"}
    }
  ]
}
```
