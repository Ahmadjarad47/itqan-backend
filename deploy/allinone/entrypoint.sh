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
# APP_DOMAIN is pasted into the web server's configuration below.
case "${APP_DOMAIN:-}" in
  *[!A-Za-z0-9.-]*) refuse "APP_DOMAIN must be a host name or an IPv4 address (letters, digits, dots and hyphens)." ;;
esac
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
# The object store and the web server run as users of their own, so neither can read the API's secrets.
# Recursive because volumes made by earlier versions are owned by "app".
chown -R weed:weed "$DATA/storage"
chown -R caddy:caddy "$DATA/caddy" "$DATA/caddy-config"
chmod 700 "$DATA/postgres"
# Spec 20: the backups made from the admin screen live in the one data volume; only the API (user app) may read them.
mkdir -p "$DATA/backups"
chown app:app "$DATA/backups"
chmod 700 "$DATA/backups"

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
# Added later than the others, so an existing volume gets it here.
if ! grep -q '^GENERATED_REDIS_PASSWORD=' "$SECRETS"; then
  (umask 077; echo "GENERATED_REDIS_PASSWORD=$(head -c 24 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 32)" >> "$SECRETS")
fi
chmod 600 "$SECRETS"
# shellcheck disable=SC1090
. "$SECRETS"
REDIS_PASSWORD="$GENERATED_REDIS_PASSWORD"
export DB_PASSWORD="${DB_PASSWORD:-$GENERATED_DB_PASSWORD}"
export STORAGE_ACCESS_KEY="${STORAGE_ACCESS_KEY:-$GENERATED_STORAGE_ACCESS_KEY}"
export STORAGE_SECRET_KEY="${STORAGE_SECRET_KEY:-$GENERATED_STORAGE_SECRET_KEY}"
export JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-$GENERATED_JWT_SIGNING_KEY}"

export ADMIN_EMAIL="${ADMIN_EMAIL:-admin@example.com}"
export COMPANY_CODE="${COMPANY_CODE:-RAD}"
export COMPANY_NAME="${COMPANY_NAME:-Company}"
export OPENAPI_ENABLED="${OPENAPI_ENABLED:-false}"
export OFFICE_JWT_SECRET="${OFFICE_JWT_SECRET:-}"
export PG_MAJOR

# PostgreSQL: create the cluster once, and make sure the role and database exist with the current password.
as_postgres() { runuser -u postgres -- "$@"; }
BIN="/usr/lib/postgresql/$PG_MAJOR/bin"
if [ ! -s "$DATA/postgres/PG_VERSION" ]; then
  as_postgres "$BIN/initdb" -D "$DATA/postgres" --encoding=UTF8 --locale=C.UTF-8 --auth-local=peer --auth-host=scram-sha-256 >/dev/null
fi
# Clusters made by earlier versions let every local process in as any user without a password.
sed -i -E 's/^(local[[:space:]].*[[:space:]])trust[[:space:]]*$/\1peer/' "$DATA/postgres/pg_hba.conf"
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

# Each secret goes only to the program that needs it, in a file only that program's user can read.
quote() { printf "'%s'" "$(printf '%s' "$1" | sed "s/'/'\\\\''/g")"; }
mkdir -p /run/erp101
chmod 755 /run/erp101
rm -f /run/erp101/api.env /run/erp101/redis.conf /run/erp101/s3.json
(
  umask 077
  for name in DB_PASSWORD REDIS_PASSWORD STORAGE_ACCESS_KEY STORAGE_SECRET_KEY JWT_SIGNING_KEY ADMIN_PASSWORD DEMO_PASSWORD OFFICE_JWT_SECRET; do
    eval "value=\${$name}"
    printf '%s=%s\n' "$name" "$(quote "$value")"
  done > /run/erp101/api.env
  printf 'requirepass %s\n' "$REDIS_PASSWORD" > /run/erp101/redis.conf
  printf '{"identities":[{"name":"erp101","credentials":[{"accessKey":"%s","secretKey":"%s"}],"actions":["Admin","Read","Write","List","Tagging"]}]}\n' \
    "$STORAGE_ACCESS_KEY" "$STORAGE_SECRET_KEY" > /run/erp101/s3.json
)
chown app:app /run/erp101/api.env
chown redis:redis /run/erp101/redis.conf
chown weed:weed /run/erp101/s3.json
chmod 400 /run/erp101/api.env /run/erp101/redis.conf /run/erp101/s3.json

exec env -u DB_PASSWORD -u REDIS_PASSWORD -u STORAGE_ACCESS_KEY -u STORAGE_SECRET_KEY -u JWT_SIGNING_KEY -u ADMIN_PASSWORD -u DEMO_PASSWORD -u OFFICE_JWT_SECRET \
  -u GENERATED_DB_PASSWORD -u GENERATED_STORAGE_ACCESS_KEY -u GENERATED_STORAGE_SECRET_KEY -u GENERATED_JWT_SIGNING_KEY -u GENERATED_REDIS_PASSWORD \
  /usr/bin/supervisord -c /etc/supervisor/supervisord.conf
