# Build context: crm/ project root (required because CRM.Api references aspire/CRM.ServiceDefaults)
# Usage: docker build -f backend/Dockerfile -t crm-backend .

# ── Stage 1: Build ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# NativeAOT requires clang linker
RUN apt-get update && apt-get install -y --no-install-recommends clang zlib1g-dev \
    && rm -rf /var/lib/apt/lists/*

# EF migration bundle tool
RUN dotnet tool install --global dotnet-ef
ENV PATH="$PATH:/root/.dotnet/tools"

# Copy solution and project files first for layer-cached restore
COPY ./CRM.slnx .
COPY ./backend/Domain/CRM.Domain.csproj                           backend/Domain/
COPY ./backend/Application/CRM.Application.csproj                 backend/Application/
COPY ./backend/Persistence/CRM.Persistence.csproj                 backend/Persistence/
COPY ./backend/Infrastructure/CRM.Infrastructure.csproj           backend/Infrastructure/
COPY ./backend/Api/CRM.Api.csproj                                 backend/Api/
COPY ./aspire/CRM.ServiceDefaults/CRM.ServiceDefaults.csproj      aspire/CRM.ServiceDefaults/

RUN dotnet restore backend/Api/CRM.Api.csproj

# Copy source and publish
COPY ./backend/   backend/
COPY ./aspire/CRM.ServiceDefaults/   aspire/CRM.ServiceDefaults/

# NativeAOT binary (PublishAot=true is set in CRM.Api.csproj)
RUN dotnet publish backend/Api/CRM.Api.csproj -c Release -o /app/publish

# EF migration bundle — framework-dependent self-contained executable; runs before app starts
RUN dotnet ef migrations bundle \
    --project backend/Persistence/CRM.Persistence.csproj \
    --startup-project backend/Api/CRM.Api.csproj \
    --output /app/efbundle \
    --self-contained

# ── Stage 2: Runtime ───────────────────────────────────────────────────────────
# NativeAOT binary needs only native OS deps — no managed .NET runtime
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS runtime
WORKDIR /app

# libgssapi-krb5-2 is probed by Npgsql at startup; without it a harmless warning is logged
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

RUN groupadd --system appgroup && useradd --system --gid appgroup --no-create-home appuser

COPY --from=build /app/publish .
COPY --from=build /app/efbundle ./efbundle

# Startup: apply pending migrations, then start the NativeAOT binary
RUN printf '#!/bin/sh\n/app/efbundle\nexec /app/CRM.Api\n' > /app/start.sh \
    && chmod +x /app/start.sh

RUN chown -R appuser:appgroup /app

USER appuser

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["/app/start.sh"]
