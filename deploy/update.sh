#!/usr/bin/env bash
# Runs on the server after deploy.ps1 copied and extracted the new version:
#   bash deploy/update.sh internal|public [commit]
# 1. backs up the database (keeps the last 10 in ~/erp101-backups)
# 2. rebuilds the API image and restarts what changed (data volumes are kept)
# 3. waits until /health answers, or prints the API log and fails
set -euo pipefail

mode="${1:-internal}"
commit="${2:-unknown}"
cd "$(dirname "$0")/.."

files=(-f docker-compose.prod.yml)
if [ "$mode" = internal ]; then
  files+=(-f docker-compose.internal.yml)
fi
compose() { docker compose "${files[@]}" "$@"; }

env_value() { grep -E "^$1=" .env | tail -n1 | cut -d= -f2- || true; }
domain="$(env_value API_DOMAIN)"
if [ "$mode" = internal ]; then
  port="$(env_value HTTPS_PORT)"
  url="https://${domain}:${port:-8443}/health"
else
  url="https://${domain}/health"
fi

backups="${BACKUP_DIR:-$HOME/erp101-backups}"
if compose ps --status running --services | grep -qx postgres; then
  # The dump holds every record and password hash: owner only, for the folder and the files.
  umask 077
  mkdir -p "$backups"
  chmod 700 "$backups"
  chmod 600 "$backups"/*.dump 2>/dev/null || true
  file="$backups/erp101-$(date +%F-%H%M%S).dump"
  echo "==> Backing up the database to $file"
  compose exec -T postgres pg_dump -U erp101 -Fc erp101 > "$file"
  ls -1t "$backups"/*.dump | tail -n +11 | xargs -r rm --
else
  echo "==> No running database yet, skipping the backup"
fi

umask 022 # the strict mask was for the backups only
chmod 600 .env
echo "==> Building and starting version $commit"
compose up -d --build

echo "==> Waiting for $url"
for _ in $(seq 1 60); do
  if curl -fsk --max-time 3 "$url" > /dev/null; then
    echo "==> Healthy: version $commit is live"
    exit 0
  fi
  sleep 2
done

echo "!! Not healthy after 2 minutes. Last API log lines:" >&2
compose logs api --tail 40 >&2
exit 1
