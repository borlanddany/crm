---
sidebar_position: 1
title: Permissions
---

# Permissions & Role Model

## Overview

Permissions are stored as custom attributes on the Keycloak user and cached in Valkey for 30 minutes. The backend validates permissions on every protected resolver call without hitting Keycloak on each request.

## Roles

| Keycloak Role | Description |
|---------------|-------------|
| `role:admin` | Full access to all entities and admin operations |
| `role:manager` | Read/write clients and tickets; read-only products/employees |
| `role:user` | Read-only access to own entities |

## Permission strings

| Permission | Meaning |
|-----------|---------|
| `perm:clients.read` | List and view client records |
| `perm:clients.write` | Create and update clients |
| `perm:tickets.read` | List and view support tickets |
| `perm:tickets.manage` | Create and update ticket status |
| `perm:products.read` | List and view products |
| `perm:employees.view` | List and view employee records |

## Role to permission mapping

| Permission | admin | manager | user |
|-----------|:-----:|:-------:|:----:|
| `perm:clients.read` | ✓ | ✓ | ✓ |
| `perm:clients.write` | ✓ | ✓ | — |
| `perm:tickets.read` | ✓ | ✓ | ✓ |
| `perm:tickets.manage` | ✓ | ✓ | — |
| `perm:products.read` | ✓ | ✓ | ✓ |
| `perm:employees.view` | ✓ | ✓ | — |

## Permission cache flow

```mermaid
sequenceDiagram
    participant Resolver
    participant PermSvc as PermissionService
    participant Valkey
    participant KC as Keycloak Admin API

    Resolver->>PermSvc: GetPermissionsAsync(userId)
    PermSvc->>Valkey: GET perm:user:{userId}
    alt cache hit
        Valkey-->>PermSvc: JSON list<string>
        PermSvc-->>Resolver: List<string>
    else cache miss
        Valkey-->>PermSvc: (nil)
        PermSvc->>KC: GET /admin/realms/crm/users/{id}/role-mappings
        KC-->>PermSvc: role mappings
        PermSvc->>PermSvc: map roles → perm:* strings
        PermSvc->>Valkey: SET perm:user:{userId} <json> EX 1800
        PermSvc-->>Resolver: List<string>
    end
```

## Cache key format

```
perm:user:{keycloak-user-id}
```

TTL: **1800 seconds** (30 minutes).

## Cache invalidation

Flush the cache for a single user after role changes:

```bash
curl -X POST \
  "http://localhost:5000/internal/cache/permissions/flush?userId=<keycloak-user-id>" \
  -H "Authorization: Bearer <service-account-token>"
```

Flush all caches:

```bash
curl -X POST \
  "http://localhost:5000/internal/cache/permissions/flush" \
  -H "Authorization: Bearer <service-account-token>"
```

## Implementation

The serialization uses STJ source generation (AOT-safe):

```csharp
// Serialize
var json = JsonSerializer.Serialize(permissions, CrmJsonContext.Default.ListString);
await db.StringSetAsync(cacheKey, json, (TimeSpan?)CacheTtl, When.Always, CommandFlags.None);

// Deserialize
var json = await db.StringGetAsync(cacheKey);
return JsonSerializer.Deserialize(json!, CrmJsonContext.Default.ListString);
```
