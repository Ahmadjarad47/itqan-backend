#!/bin/sh
# The API listens on 5000 (the object store keeps 8080 for its volume server).
# Starts the API once PostgreSQL, Redis and the object store answer (they start in the same container, a little earlier).
set -eu

wait_for() { # name, command...
  name="$1"; shift
  for _ in $(seq 1 120); do
    if "$@" >/dev/null 2>&1; then return 0; fi
    sleep 1
  done
  echo "run-api: $name did not become ready" >&2
  exit 1
}

# The secrets, readable by this user only (written by entrypoint.sh).
# shellcheck disable=SC1091
. /run/erp101/api.env

wait_for postgres pg_isready -h 127.0.0.1 -p 5432 -U erp101 -d erp101
wait_for redis env REDISCLI_AUTH="$REDIS_PASSWORD" sh -c 'redis-cli -h 127.0.0.1 ping | grep -q PONG'
wait_for storage curl -s -o /dev/null --max-time 2 http://127.0.0.1:8333/

export ASPNETCORE_URLS="http://127.0.0.1:5000"
export ConnectionStrings__Database="Host=127.0.0.1;Port=5432;Database=erp101;Username=erp101;Password=${DB_PASSWORD};Gss Encryption Mode=Disable"
export ConnectionStrings__Cache="127.0.0.1:6379,password=${REDIS_PASSWORD}"
export Storage__Endpoint="http://127.0.0.1:8333"
export Storage__AccessKey="${STORAGE_ACCESS_KEY}"
export Storage__SecretKey="${STORAGE_SECRET_KEY}"
export Database__MigrateOnStartup="true"
export ForwardedHeaders__Enabled="true"
export Jwt__SigningKey="${JWT_SIGNING_KEY}"
export Seed__AdminEmail="${ADMIN_EMAIL}"
export Seed__AdminPassword="${ADMIN_PASSWORD}"
export Seed__CompanyCode="${COMPANY_CODE}"
export Seed__CompanyName="${COMPANY_NAME}"
export RateLimiting__AuthPerMinute="${AUTH_PER_MINUTE:-10}"
export Seed__Demo="${SEED_DEMO}"
export Seed__DemoPassword="${DEMO_PASSWORD}"
export OpenApi__Enabled="${OPENAPI_ENABLED}"

# Spec 20: backups from the admin screen. The tools are the ones of the PostgreSQL server installed in this image (Dockerfile.allinone sets PG_MAJOR).
export Backups__Directory="/data/backups"
export Backups__ToolsDirectory="/usr/lib/postgresql/${PG_MAJOR:-16}/bin"
# Structured logs always go to the console (docker logs). With SEQ_URL set (docker-compose.allinone.yml starts a Seq service),
# they also go to Seq; without it the Seq sink is pointed at a closed port, so it only drops what it cannot deliver.
export Serilog__WriteTo__1__Args__serverUrl="${SEQ_URL:-http://127.0.0.1:1}"

# Spec 18: the Office editor runs as its own container ("office") and is switched on by giving this container the shared secret. The document server
# reaches the API on the web server's plain port 8000 and may be fetched from http://office; its callbacks name the address the browser used.
if [ -n "${OFFICE_JWT_SECRET:-}" ]; then
  export OnlyOffice__Enabled="true"
  export OnlyOffice__JwtSecret="${OFFICE_JWT_SECRET}"
  export OnlyOffice__DocServerInternalUrl="http://office"
  export OnlyOffice__ApiInternalUrl="http://erp101:8000"
  if [ -n "${OFFICE_PUBLIC_URL:-}" ]; then
    export OnlyOffice__DocServerPublicUrl="${OFFICE_PUBLIC_URL}"
  elif [ -n "${APP_DOMAIN:-}" ]; then
    export OnlyOffice__DocServerPublicUrl="https://${APP_DOMAIN}:${PUBLIC_HTTPS_PORT:-8443}/office"
  else
    export OnlyOffice__DocServerPublicUrl="http://localhost:${PUBLIC_HTTP_PORT:-8090}/office"
  fi
fi

exec dotnet /app/Erp101.Api.dll
