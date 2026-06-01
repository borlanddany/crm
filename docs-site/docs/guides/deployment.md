---
sidebar_position: 2
title: Deployment
---

# Deployment Guide

## Overview

The CRM platform is deployed to Kubernetes using Helm. Docker images are built and published via GitHub Actions and stored in GHCR.

## CI/CD pipeline

```
Push to branch  ──►  build-and-test.yml   (lint, build, test)
Merge to main   ──►  publish-images.yml   (build + push Docker images tagged with git SHA + "latest")
Push a tag      ──►  deploy.yml           (Helm upgrade to Kubernetes)
```

## Required GitHub Secrets

| Secret | Description |
|--------|-------------|
| `KUBECONFIG_B64` | Base64-encoded kubeconfig for the target cluster |
| `DB_CONNECTION_STRING` | PostgreSQL connection string used by the migration job |

The deploy workflow uses `GITHUB_TOKEN` automatically for GHCR.

---

## First-time cluster setup

### 1. Install External Secrets Operator

```bash
helm repo add external-secrets https://charts.external-secrets.io
helm install external-secrets external-secrets/external-secrets \
  -n external-secrets-system --create-namespace
```

### 2. Create ClusterSecretStore

```bash
kubectl apply -f infra/k8s/cluster-secret-store.yaml
```

### 3. Populate secrets

Required paths (AWS Parameter Store — adjust for other backends):

```
/crm/backend/db-connection-string
/crm/backend/keycloak-client-secret
/crm/backend/redis-connection-string
/crm/backend/keycloak-authority
/crm/frontend/keycloak-url
/crm/frontend/graphql-api-url
/crm/frontend/otel-endpoint
```

### 4. Install ingress-nginx

```bash
helm upgrade --install ingress-nginx ingress-nginx/ingress-nginx \
  --namespace ingress-nginx --create-namespace
```

### 5. Install cert-manager

```bash
helm repo add jetstack https://charts.jetstack.io
helm install cert-manager jetstack/cert-manager \
  --namespace cert-manager --create-namespace \
  --set installCRDs=true
```

---

## Deploy a release

```bash
git tag v1.2.3
git push origin v1.2.3
```

The `deploy.yml` workflow will:
1. Run a Kubernetes Job to apply EF Core migrations.
2. Perform `helm upgrade --install crm` with the new image tags.
3. Wait for rollout to complete.

---

## Manual Helm deploy

```bash
# Dry-run first
helm upgrade --install crm infra/helm/crm \
  --namespace crm --create-namespace \
  --set backend.image.tag=<sha> \
  --set frontend.image.tag=<sha> \
  --dry-run

# Real deploy
helm upgrade --install crm infra/helm/crm \
  --namespace crm --create-namespace \
  --set backend.image.tag=<sha> \
  --set frontend.image.tag=<sha> \
  --atomic --timeout 5m
```

## Generate Helm chart from Aspire manifest

```bash
aspire publish -o infra/helm/generated
```

The manually maintained production chart lives at `infra/helm/crm/` and includes ExternalSecrets, HPA, and the EF migration job.

---

## Rollback

```bash
helm history crm -n crm
helm rollback crm <REVISION> -n crm
```

---

## Scaling

The HPA handles automatic scaling. To scale manually:

```bash
kubectl scale deployment crm-backend  --replicas=4 -n crm
kubectl scale deployment crm-frontend --replicas=4 -n crm
```

---

## Monitoring

- Traces and metrics are exported via OTLP to the configured collector.
- Health endpoint: `GET /health` on the backend.
- Readiness/liveness probes are configured in the Helm templates.

---

## Keycloak in production

Deploy Keycloak separately (not via this Helm chart). Import the realm:

```bash
# Via Keycloak CLI inside the container
/opt/keycloak/bin/kc.sh import --file /path/to/realm-crm.json
```

Or via the Admin REST API:

```bash
curl -X POST "https://<keycloak-host>/admin/realms" \
  -H "Authorization: Bearer <admin-token>" \
  -H "Content-Type: application/json" \
  -d @infra/keycloak/realm-crm.json
```
