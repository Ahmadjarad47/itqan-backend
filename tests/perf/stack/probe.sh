#!/bin/sh
# One request at a time against the perf stack: status, time, size, SQL statements and database time per endpoint.
# Run on the server, from the stack's folder: sh probe.sh   (reads ../../../../.env or $ENVFILE)
. "${ENVFILE:-$HOME/erp101-perf/.env}"
IP=$(docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' erp101-perf-caddy-1)
B=http://$IP/api/v1
pg() { docker exec erp101-perf-postgres-1 psql -X -U erp101 -d erp101 -tA -F' ' -c "$1" < /dev/null; }
tok() { printf '{"email":"%s@factory.example","password":"%s"}' "$1" "$DEMO_PASSWORD" | curl -s -H 'Content-Type: application/json' --data-binary @- $B/auth/login | sed -n 's/.*"accessToken":"\([^"]*\)".*/\1/p'; }
PM=$(tok load2); ADM=$(tok load10); STORE=$(tok load12); BUY=$(tok load1); OP=$(tok load14)
pg "create extension if not exists pg_stat_statements" >/dev/null
PID=$(curl -s -H "Authorization: Bearer $PM" "$B/projects?pageSize=5" | grep -oE '"id":"[0-9a-f-]{36}"' | head -1 | cut -d'"' -f4)
printf '%-46s %4s %9s %10s %5s %9s\n' endpoint code seconds bytes sql db_ms
probe() { # token path
  pg "select pg_stat_statements_reset()" >/dev/null
  r=$(curl -s -o /dev/null --max-time 120 -H 'Accept-Encoding: identity' -H "Authorization: Bearer $1" -w '%{http_code} %{time_total} %{size_download}' "$B/$2")
  s=$(pg "select coalesce(sum(calls),0), round(coalesce(sum(total_exec_time),0)::numeric,1) from pg_stat_statements where query not ilike '%pg_stat_statements%'")
  printf '%-46s %4s %9s %10s %5s %9s\n' "$(echo "$2" | sed "s/$PID/{id}/")" $r $s
}
for q in "projects?pageSize=50" "projects/$PID/tree" "materials?pageSize=50" "materials?pageSize=50&page=500" "materials?q=LM-0123&pageSize=50" \
  "stock/movements?pageSize=50" "stock/movements?pageSize=50&page=1000" "purchases?pageSize=50" "purchases?pageSize=50&q=%D8%B7%D9%84%D8%A8+%D8%AA%D9%88%D8%B1%D9%8A%D8%AF+999" \
  "requisitions?pageSize=50" "employees?pageSize=50" ; do probe "$ADM" "$q"; probe "$ADM" "$q"; done | awk 'NR%2==0'
for q in "inventory/dashboard" "suppliers" "tasks"; do probe "$ADM" "$q"; done
probe "$OP" "tasks/mine"
echo "--- memory after the probes"; docker stats --no-stream --format '{{.Name}} {{.MemUsage}} cpu={{.CPUPerc}}' | grep erp101-perf
docker inspect -f '{{.Name}} restarts={{.RestartCount}} oom={{.State.OOMKilled}}' erp101-perf-api-1 erp101-perf-postgres-1
