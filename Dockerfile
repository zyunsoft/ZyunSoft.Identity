# syntax=docker/dockerfile:1.7

ARG DOTNET_VERSION=10.0
ARG NODE_MAJOR=25

# =============================================================================
# Build base
# Містить лише інструменти, необхідні для збірки застосунку.
# Використовується як build, так і dev stage.
# =============================================================================

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build-base

WORKDIR /workspace

ARG NODE_MAJOR

ENV DEBIAN_FRONTEND=noninteractive \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
    NUGET_XMLDOC_MODE=skip

RUN --mount=type=cache,target=/var/cache/apt,sharing=locked \
    --mount=type=cache,target=/var/lib/apt/lists,sharing=locked \
    apt-get update \
    && apt-get install -y --no-install-recommends \
        ca-certificates \
        curl \
        gnupg \
    && mkdir -p /etc/apt/keyrings \
    && curl -fsSL https://deb.nodesource.com/gpgkey/nodesource-repo.gpg.key \
        | gpg --dearmor -o /etc/apt/keyrings/nodesource.gpg \
    && echo "deb [signed-by=/etc/apt/keyrings/nodesource.gpg] https://deb.nodesource.com/node_${NODE_MAJOR}.x nodistro main" \
        > /etc/apt/sources.list.d/nodesource.list \
    && apt-get update \
    && apt-get install -y --no-install-recommends nodejs \
    && npm install --global corepack \
    && corepack enable \
    && corepack install --global yarn@stable


# =============================================================================
# Development container
# Цей stage будується лише тоді, коли target=dev.
# Production build його не використовує.
# =============================================================================

FROM build-base AS dev

WORKDIR /workspace

RUN --mount=type=cache,target=/var/cache/apt,sharing=locked \
    --mount=type=cache,target=/var/lib/apt/lists,sharing=locked \
    set -eux; \
    . /etc/os-release; \
    distro="${ID}"; \
    codename="${VERSION_CODENAME}"; \
    install -m 0755 -d /etc/apt/keyrings; \
    curl -fsSL "https://download.docker.com/linux/${distro}/gpg" \
        -o /etc/apt/keyrings/docker.asc; \
    chmod a+r /etc/apt/keyrings/docker.asc; \
    echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/${distro} ${codename} stable" \
        > /etc/apt/sources.list.d/docker.list; \
    apt-get update; \
    apt-get install -y --no-install-recommends \
        make \
        openssh-client \
        docker-buildx-plugin \
        docker-ce-cli \
        docker-compose-plugin


# =============================================================================
# Restore
# Окремий stage для кешування NuGet та Yarn залежностей.
# =============================================================================

FROM build-base AS restore

WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ZyunSoft.Identity.slnx ./
COPY package.json yarn.lock .yarnrc.yml ./

COPY src/ZyunSoft.Identity.ApiClient/ZyunSoft.Identity.ApiClient.csproj \
    src/ZyunSoft.Identity.ApiClient/

COPY src/ZyunSoft.Identity.Migrator/ZyunSoft.Identity.Migrator.csproj \
    src/ZyunSoft.Identity.Migrator/

COPY src/ZyunSoft.Identity.Service/ZyunSoft.Identity.Service.csproj \
    src/ZyunSoft.Identity.Service/

COPY src/ZyunSoft.Identity.Service.SharedKernel/ZyunSoft.Identity.Service.SharedKernel.csproj \
    src/ZyunSoft.Identity.Service.SharedKernel/

COPY src/ZyunSoft.Identity.Service.Platform/ZyunSoft.Identity.Service.Platform.csproj \
    src/ZyunSoft.Identity.Service.Platform/

COPY src/ZyunSoft.Identity.Service.Features.AuthFlow/ZyunSoft.Identity.Service.Features.AuthFlow.csproj \
    src/ZyunSoft.Identity.Service.Features.AuthFlow/

COPY src/ZyunSoft.Identity.Service.Features.Session/ZyunSoft.Identity.Service.Features.Session.csproj \
    src/ZyunSoft.Identity.Service.Features.Session/

COPY src/ZyunSoft.Identity.Service.Features.User/ZyunSoft.Identity.Service.Features.User.csproj \
    src/ZyunSoft.Identity.Service.Features.User/

COPY src/ZyunSoft.Identity.Service.Features.Project/ZyunSoft.Identity.Service.Features.Project.csproj \
    src/ZyunSoft.Identity.Service.Features.Project/

COPY src/ZyunSoft.Identity.Service.Workflows/ZyunSoft.Identity.Service.Workflows.csproj \
    src/ZyunSoft.Identity.Service.Workflows/

RUN --mount=type=cache,id=zyunsoft-identity-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore ZyunSoft.Identity.slnx

RUN --mount=type=cache,id=zyunsoft-identity-yarn,target=/root/.yarn/berry/cache,sharing=locked \
    yarn install --immutable


# =============================================================================
# Publish
# =============================================================================

FROM restore AS build

WORKDIR /src

COPY . .

RUN --mount=type=cache,id=zyunsoft-identity-yarn,target=/root/.yarn/berry/cache,sharing=locked \
    yarn build

RUN --mount=type=cache,id=zyunsoft-identity-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore ZyunSoft.Identity.slnx

RUN --mount=type=cache,id=zyunsoft-identity-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/ZyunSoft.Identity.Service/ZyunSoft.Identity.Service.csproj \
        --configuration Release \
        --output /app/service \
        --no-restore \
        /p:UseAppHost=false \
        /p:ContinuousIntegrationBuild=true

RUN --mount=type=cache,id=zyunsoft-identity-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/ZyunSoft.Identity.Migrator/ZyunSoft.Identity.Migrator.csproj \
        --configuration Release \
        --output /app/migrator \
        --no-restore \
        /p:UseAppHost=false \
        /p:ContinuousIntegrationBuild=true


# =============================================================================
# Runtime
# =============================================================================

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS runtime

RUN --mount=type=cache,target=/var/cache/apt,sharing=locked \
    --mount=type=cache,target=/var/lib/apt/lists,sharing=locked \
    apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ARG VERSION=dev
ARG REVISION=unknown
ARG SOURCE_URL=https://github.com/zyunsoft/ZyunSoft.Identity

LABEL org.opencontainers.image.title="ZyunSoft.Identity" \
      org.opencontainers.image.description="ZyunSoft Identity service" \
      org.opencontainers.image.source="${SOURCE_URL}" \
      org.opencontainers.image.version="${VERSION}" \
      org.opencontainers.image.revision="${REVISION}"

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1

WORKDIR /app

COPY --from=build --chown=app:app /app/service ./service
COPY --from=build --chown=app:app /app/migrator ./migrator

EXPOSE 8080

USER app

WORKDIR /app/service

ENTRYPOINT ["dotnet", "ZyunSoft.Identity.Service.dll"]
