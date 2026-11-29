#!/bin/sh
# Container start: prepares /data (the only volume), creates the database on the first start, picks the web server's mode, then
# hands over to supervisord (PostgreSQL, Redis, object store, API, Caddy).
set -eu

DATA=/data
export SEED_DEMO="${SEED_DEMO:-false}"
export DEMO_PASSWORD="${DEMO_PASSWORD:-}"
export ADMIN_PASSWORD="${ADMIN_PASSWORD:-}"

# No password ships with the image. Checked before anything is created, so a refused first start leaves no half-made database.
refuse() { echo "erp101: $1" >&2; exit 1; }
demo="$(printf '%s' "$SEED_DEMO" | tr '[:upper:]' '[:lower:]')"
# The API reads the demo password on every start while demo data is on.
if [ "$demo" = "true" ] && [ -z "$DEMO_PASSWORD" ]; then
  refuse "SEED_DEMO=true needs DEMO_PASSWORD (compose: APP_DEMO_PASSWORD)."
fi
# The administrator's password is read only when the database is first seeded.
if [ ! -s "$DATA/postgres/PG_VERSION" ]; then
  [ -n "$ADMIN_PASSWORD" ] || refuse "first start: set ADMIN_PASSWORD (compose: APP_ADMIN_PASSWORD)."
  if [ "$demo" != "true" ] && [ "$ADMIN_PASSWORD" = "Admin12345" ]; then
    refuse "Admin12345 is the published development password; choose another ADMIN_PASSWORD (compose: APP_ADMIN_PASSWORD)."
  fi
fi

mkdir -p "$DATA/postgres" "$DATA/redis" "$DATA/storage" "$DATA/caddy" "$DATA/caddy-config" /run/postgresql
chown postgres:postgres "$DATA/postgres" /run/postgresql
chown redis:redis "$DATA/redis"
chown app:app "$DATA/storage" "$DATA/caddy" "$DATA/caddy-config"
chmod 700 "$DATA/postgres"

# Secrets nobody has to invent: created once, kept in the volume, never printed.
SECRETS="$DATA/secrets.env"
if [ ! -f "$SECRETS" ]; then
  # In a subshell: the strict umask is for this file only. Left on, the web server's config further down would be
  # created readable by root alone, and Caddy (which runs as "app") could not start on the very first run.
  (
    umask 077
    {
      echo "GENERATED_DB_PASSWORD=$(head -c 24 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 32)"
      echo "GENERATED_STORAGE_ACCESS_KEY=erp101"
      echo "GENERATED_STORAGE_SECRET_KEY=$(head -c 24 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 32)"
      echo "GENERATED_JWT_SIGNING_KEY=$(head -c 48 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 64)"
    } > "$SECRETS"
  )
fi
# shellcheck disable=SC1090
. "$SECRETS"
export DB_PASSWORD="${DB_PASSWORD:-$GENERATED_DB_PASSWORD}"
export STORAGE_ACCESS_KEY="${STORAGE_ACCESS_KEY:-$GENERATED_STORAGE_ACCESS_KEY}"
export STORAGE_SECRET_KEY="${STORAGE_SECRET_KEY:-$GENERATED_STORAGE_SECRET_KEY}"
export JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-$GENERATED_JWT_SIGNING_KEY}"

export ADMIN_EMAIL="${ADMIN_EMAIL:-admin@example.com}"
export COMPANY_CODE="${COMPANY_CODE:-RAD}"
export COMPANY_NAME="${COMPANY_NAME:-Company}"
export OPENAPI_ENABLED="${OPENAPI_ENABLED:-false}"
export PG_MAJOR

# PostgreSQL: create the cluster once, and make sure the role and database exist with the current password.
as_postgres() { runuser -u postgres -- "$@"; }
BIN="/usr/lib/postgresql/$PG_MAJOR/bin"
if [ ! -s "$DATA/postgres/PG_VERSION" ]; then
  as_postgres "$BIN/initdb" -D "$DATA/postgres" --encoding=UTF8 --locale=C.UTF-8 --auth-local=trust --auth-host=scram-sha-256 >/dev/null
fi
as_postgres "$BIN/pg_ctl" -D "$DATA/postgres" -w -o "-c listen_addresses='' -c unix_socket_directories=/run/postgresql" start >/dev/null
as_postgres psql -h /run/postgresql -d postgres -v ON_ERROR_STOP=1 -q <<SQL
DO \$\$ BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'erp101') THEN CREATE ROLE erp101 LOGIN; END IF;
END \$\$;
ALTER ROLE erp101 PASSWORD '${DB_PASSWORD}';
SQL
if ! as_postgres psql -h /run/postgresql -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='erp101'" | grep -q 1; then
  as_postgres createdb -h /run/postgresql -O erp101 erp101
fi
as_postgres "$BIN/pg_ctl" -D "$DATA/postgres" -w stop >/dev/null

# Web server: plain HTTP on 8000 by default; with APP_DOMAIN set it serves HTTPS on 8443 with its own local certificate
# (the refresh cookie is Secure, so any address other than localhost needs HTTPS: set APP_DOMAIN to the host name or IP).
if [ -n "${APP_DOMAIN:-}" ]; then
  sed "s/__DOMAIN__/${APP_DOMAIN}/g" /etc/caddy/Caddyfile.https > /etc/caddy/Caddyfile
else
  cp /etc/caddy/Caddyfile.http /etc/caddy/Caddyfile
fi

exec /usr/bin/supervisord -c /etc/supervisor/supervisord.conf
