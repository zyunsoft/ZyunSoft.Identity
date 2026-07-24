ARG DOTNET_VERSION=10.0
ARG NODE_MAJOR=25

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS dev
WORKDIR /workspace

ARG NODE_MAJOR
ENV DEBIAN_FRONTEND=noninteractive
RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates curl gnupg make openssh-client \
    && mkdir -p /etc/apt/keyrings \
    && curl -fsSL https://deb.nodesource.com/gpgkey/nodesource-repo.gpg.key \
        | gpg --dearmor -o /etc/apt/keyrings/nodesource.gpg \
    && echo "deb [signed-by=/etc/apt/keyrings/nodesource.gpg] https://deb.nodesource.com/node_${NODE_MAJOR}.x nodistro main" \
        > /etc/apt/sources.list.d/nodesource.list \
    && curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc \
    && chmod a+r /etc/apt/keyrings/docker.asc \
    && printf "Types: deb\nURIs: https://download.docker.com/linux/ubuntu\nSuites: %s\nComponents: stable\nSigned-By: /etc/apt/keyrings/docker.asc\n" "$(. /etc/os-release && echo "${UBUNTU_CODENAME:-$VERSION_CODENAME}")" \
        > /etc/apt/sources.list.d/docker.sources \
    && apt-get update \
    && apt-get install -y --no-install-recommends docker-buildx-plugin docker-ce-cli docker-compose-plugin nodejs \
    && npm install --global corepack \
    && corepack enable \
    && corepack install --global yarn@stable \
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/*

FROM dev AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ZyunSoft.Identity.sln ./
COPY package.json yarn.lock .yarnrc.yml ./
COPY src/ZyunSoft.Identity.ApiClient/ZyunSoft.Identity.ApiClient.csproj src/ZyunSoft.Identity.ApiClient/
COPY src/ZyunSoft.Identity.Migrator/ZyunSoft.Identity.Migrator.csproj src/ZyunSoft.Identity.Migrator/
COPY src/ZyunSoft.Identity.Service/ZyunSoft.Identity.Service.csproj src/ZyunSoft.Identity.Service/
COPY src/ZyunSoft.Identity.Service.SharedKernel/ZyunSoft.Identity.Service.SharedKernel.csproj src/ZyunSoft.Identity.Service.SharedKernel/
COPY src/ZyunSoft.Identity.Service.Platform/ZyunSoft.Identity.Service.Platform.csproj src/ZyunSoft.Identity.Service.Platform/
COPY src/ZyunSoft.Identity.Service.Features.AuthFlow/ZyunSoft.Identity.Service.Features.AuthFlow.csproj src/ZyunSoft.Identity.Service.Features.AuthFlow/
COPY src/ZyunSoft.Identity.Service.Features.Session/ZyunSoft.Identity.Service.Features.Session.csproj src/ZyunSoft.Identity.Service.Features.Session/
COPY src/ZyunSoft.Identity.Service.Features.User/ZyunSoft.Identity.Service.Features.User.csproj src/ZyunSoft.Identity.Service.Features.User/
COPY src/ZyunSoft.Identity.Service.Features.Project/ZyunSoft.Identity.Service.Features.Project.csproj src/ZyunSoft.Identity.Service.Features.Project/
COPY src/ZyunSoft.Identity.Service.Workflows/ZyunSoft.Identity.Service.Workflows.csproj src/ZyunSoft.Identity.Service.Workflows/
RUN dotnet restore ZyunSoft.Identity.sln
RUN yarn install --immutable

COPY . .
RUN dotnet publish src/ZyunSoft.Identity.Service/ZyunSoft.Identity.Service.csproj \
    -c Release \
    -o /app/service \
    /p:UseAppHost=false
RUN dotnet publish src/ZyunSoft.Identity.Migrator/ZyunSoft.Identity.Migrator.csproj \
    -c Release \
    -o /app/migrator \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS runtime
WORKDIR /app

ARG VERSION=dev
ARG REVISION=unknown
ARG SOURCE_URL=https://github.com/zyunsoft/ZyunSoft.Identity

LABEL org.opencontainers.image.title="ZyunSoft.Identity" \
      org.opencontainers.image.description="ZyunSoft Identity service" \
      org.opencontainers.image.source="${SOURCE_URL}" \
      org.opencontainers.image.version="${VERSION}" \
      org.opencontainers.image.revision="${REVISION}"

COPY --from=build --chown=app:app /app/service ./service/
COPY --from=build --chown=app:app /app/migrator ./migrator/

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

USER app

ENTRYPOINT ["dotnet", "/app/service/ZyunSoft.Identity.Service.dll"]
