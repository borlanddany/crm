---
sidebar_position: 2
title: Keycloak
---

# Keycloak Configuration

## Realm: `crm`

The `crm` realm is defined in `infra/keycloak/realm-crm.json` and imported automatically on first startup (via `KC_IMPORT` in Docker Compose / Aspire).

## Client: `crm-frontend`

| Setting | Value |
|---------|-------|
| Client ID | `crm-frontend` |
| Protocol | `openid-connect` |
| Access Type | `public` |
| Valid Redirect URIs | `http://localhost:3000/*` |
| Web Origins | `http://localhost:3000` |

## JWT validation

The CRM API validates the JWT using the Keycloak OIDC discovery document:

```
https://<keycloak-host>/realms/crm/.well-known/openid-configuration
```

Configuration in `appsettings.json`:

```json
{
  "Authentication": {
    "Authority": "http://localhost:8080/realms/crm",
    "Audience": "crm-frontend"
  }
}
```

The middleware validates:
- Signature against Keycloak's JWKS endpoint
- `iss` (issuer) claim equals `Authority`
- `aud` (audience) claim equals `Audience`
- Token expiry (`exp`)

## Token structure

A decoded access token looks like:

```json
{
  "sub": "a1b2c3d4-...",
  "preferred_username": "admin1",
  "realm_access": {
    "roles": ["role:admin", "offline_access", "uma_authorization"]
  },
  "resource_access": {
    "crm-frontend": {
      "roles": []
    }
  },
  "exp": 1700000000,
  "iss": "http://localhost:8080/realms/crm",
  "aud": "crm-frontend"
}
```

The `sub` claim is used as the `userId` for permission cache lookups.

## Obtaining a token (curl)

```bash
curl -s -X POST \
  http://localhost:8080/realms/crm/protocol/openid-connect/token \
  -d "grant_type=password" \
  -d "client_id=crm-frontend" \
  -d "username=admin1" \
  -d "password=Password1!" \
  | jq .
```

Sample response:

```json
{
  "access_token": "eyJhbGciOiJSUzI1NiIsInR5cCI...",
  "expires_in": 300,
  "refresh_expires_in": 1800,
  "refresh_token": "eyJhbGciOiJIUzI1NiIsInR5cCI...",
  "token_type": "Bearer"
}
```

## Realm import

### Local (Docker Compose / Aspire)

The realm file is mounted and imported automatically. No manual steps needed.

### Production

```bash
# Via Keycloak CLI inside the container
/opt/keycloak/bin/kc.sh import --file /path/to/realm-crm.json

# Via Admin REST API
ADMIN_TOKEN=$(curl -s -X POST \
  http://localhost:8080/realms/master/protocol/openid-connect/token \
  -d "grant_type=password&client_id=admin-cli&username=admin&password=admin" \
  | jq -r .access_token)

curl -X POST "http://localhost:8080/admin/realms" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d @infra/keycloak/realm-crm.json
```

## Adding a new permission

1. Add the permission string constant to `PermissionService` (e.g., `perm:reports.read`).
2. Add it to the role mapping table in `PermissionService.MapRolesToPermissions()`.
3. Update `infra/keycloak/realm-crm.json` to include the new role assignment.
4. Flush all permission caches after deploying: `POST /internal/cache/permissions/flush`.
5. Update the [Permissions](./permissions) doc.
