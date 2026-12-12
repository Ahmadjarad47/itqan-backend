# ERP101 API image. Build context = repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (cached until a project file or package version changes).
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Erp101.Domain/Erp101.Domain.csproj src/Erp101.Domain/
COPY src/Erp101.Application/Erp101.Application.csproj src/Erp101.Application/
COPY src/Erp101.Infrastructure/Erp101.Infrastructure.csproj src/Erp101.Infrastructure/
COPY src/Erp101.Api/Erp101.Api.csproj src/Erp101.Api/
RUN dotnet restore src/Erp101.Api/Erp101.Api.csproj

COPY src/ src/
RUN dotnet publish src/Erp101.Api/Erp101.Api.csproj -c Release --no-restore -o /app

# ---- dwg2dxf (LibreDWG) for the DWG viewer, spec 18 V1 ----
# Neither Ubuntu 24.04 (this image's base) nor its repositories ship libredwg-tools, so the converter is built from the release tarball (pinned
# by version and SHA-256) on the same base image, statically linked against libredwg, and only the one binary is copied to the runtime image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS libredwg
ARG LIBREDWG_VERSION=0.15
ARG LIBREDWG_SHA256=fa24ad4798fcb68ac3432bc6658f037a58d094bde764fa2ca32d86a25266b48d
RUN apt-get update \
 && apt-get install -y --no-install-recommends build-essential ca-certificates curl pkg-config python3 xz-utils \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /src
RUN curl -fsSL -o libredwg.tar.xz "https://github.com/LibreDWG/libredwg/releases/download/${LIBREDWG_VERSION}/libredwg-${LIBREDWG_VERSION}.tar.xz" \
 && echo "${LIBREDWG_SHA256}  libredwg.tar.xz" | sha256sum -c - \
 && tar -xJf libredwg.tar.xz --strip-components=1 \
 && ./configure --disable-shared --enable-static --disable-bindings --disable-docs --disable-werror \
 && make -j"$(nproc)" -C src \
 && make -j"$(nproc)" -C programs dwg2dxf \
 && strip programs/dwg2dxf \
 && ./programs/dwg2dxf --version

# Full (non-alpine) runtime image: it ships ICU, needed for Arabic culture (InvariantGlobalization=false).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
COPY --from=libredwg /src/programs/dwg2dxf /usr/local/bin/dwg2dxf

# Spec 20: pg_dump and pg_restore for the backups, the version of the database server in docker-compose (postgres:17), from the PostgreSQL apt
# repository (Ubuntu 24.04 "noble" ships 16). The tools run as the API's user and write to /data/backups, a volume (mounted by the compose files).
RUN apt-get update \
 && apt-get install -y --no-install-recommends ca-certificates curl \
 && install -d /usr/share/postgresql-common/pgdg \
 && curl -fsSL -o /usr/share/postgresql-common/pgdg/apt.postgresql.org.asc https://www.postgresql.org/media/keys/ACCC4CF8.asc \
 && . /etc/os-release \
 && echo "deb [signed-by=/usr/share/postgresql-common/pgdg/apt.postgresql.org.asc] https://apt.postgresql.org/pub/repos/apt $VERSION_CODENAME-pgdg main" > /etc/apt/sources.list.d/pgdg.list \
 && apt-get update \
 && apt-get install -y --no-install-recommends postgresql-client-17 \
 && rm -rf /var/lib/apt/lists/* \
 && mkdir -p /data/backups \
 && chown $APP_UID:$APP_UID /data/backups \
 && chmod 700 /data/backups
ENV Backups__Directory=/data/backups \
    Backups__ToolsDirectory=/usr/lib/postgresql/17/bin

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Erp101.Api.dll"]
