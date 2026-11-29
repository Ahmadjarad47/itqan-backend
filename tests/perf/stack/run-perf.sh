#!/bin/sh
# One measured run on the server: load (500 VUs) then stress (to 3000), k6 on its own cores, with samples of every
# container, .NET runtime counters and PostgreSQL statistics.   sh run-perf.sh <label>
set -u
LABEL=$1
SRC="$HOME/erp101-perf/src"
OUT="$HOME/erp101-perf/results/$LABEL"
mkdir -p "$OUT"
. "$HOME/erp101-perf/.env"
pg() { docker exec erp101-perf-postgres-1 psql -X -U erp101 -d erp101 -tA -F' | ' -c "$1" < /dev/null; }
pg "create extension if not exists pg_stat_statements" >/dev/null
docker restart erp101-perf-api-1 >/dev/null
sleep 15
pg "select pg_stat_statements_reset()" >/dev/null
pg "select pg_stat_reset()" >/dev/null
docker exec erp101-perf-redis-1 redis-cli config resetstat >/dev/null
START=$(date -u +%Y-%m-%dT%H:%M:%SZ)

(while true; do
  printf '%s load=%s | ' "$(date -u +%H:%M:%S)" "$(cut -d' ' -f1 /proc/loadavg)"
  docker stats --no-stream --format '{{.Name}}={{.CPUPerc}};{{.MemUsage}}' | grep -E '^(erp101-perf|k6-perf)' | sed 's| / [^=]*$||' | tr '\n' ' '
  printf '| active=%s lockwait=%s\n' "$(pg "select count(*) from pg_stat_activity where datname='erp101' and state='active'")" \
    "$(pg "select count(*) from pg_stat_activity where wait_event_type='Lock'")"
  sleep 8
done) >"$OUT/samples.log" 2>/dev/null &
SAMPLER=$!

docker rm -f counters-perf >/dev/null 2>&1
docker run -d --name counters-perf --cpuset-cpus 6,7 --pid=container:erp101-perf-api-1 -u "$(docker exec erp101-perf-api-1 id -u)" -e HOME=/tmp \
  -v erp101-perf_diag:/tmp -v "$OUT:/out" erp101-perf-counters \
  /tools/dotnet-counters collect -p 1 --counters System.Runtime --refresh-interval 5 --format csv -o /out/dotnet-counters.csv >/dev/null ||
  echo "counters did not start"
chmod 777 "$OUT"

run_k6() { # name script k6-args...
  name=$1
  script=$2
  shift 2
  echo "== $name start $(date -u +%H:%M:%S)"
  docker run --rm --name k6-perf --user "$(id -u)" --cpuset-cpus 6,7 --network erp101-perf_default \
    -v "$SRC/tests/perf:/perf:ro" -v "$OUT:/out" \
    -e K6_WEB_DASHBOARD=true -e K6_WEB_DASHBOARD_PORT=-1 -e K6_WEB_DASHBOARD_EXPORT=/out/$name.html \
    -e ADMIN_PASSWORD="$ADMIN_PASSWORD" -e DEMO_PASSWORD="$DEMO_PASSWORD" \
    grafana/k6:2.4.0 run --quiet -e BASE_URL=http://caddy -e USER_POOL=2000 -e PAGES=20 "$@" \
    --summary-export "/out/$name.json" "/perf/scripts/$script" >"$OUT/$name.log" 2>&1
  echo "== $name exit $? end $(date -u +%H:%M:%S)"
}
run_k6 load load.js -e VUS=500 -e RAMP=2m -e HOLD=6m
sleep 60
run_k6 stress stress.js -e VUS=3000 -e RAMP=1m -e HOLD=3m

kill $SAMPLER
docker stop -t 10 counters-perf >/dev/null 2>&1
docker rm counters-perf >/dev/null 2>&1
{
  echo "== top statements by total time (ms)"
  pg "select calls, round(total_exec_time::numeric) total_ms, round(mean_exec_time::numeric,1) mean_ms, left(regexp_replace(query,'\s+',' ','g'),170) from pg_stat_statements where query not ilike '%pg_stat%' order by total_exec_time desc limit 12"
  echo "== database"
  pg "select 'commits='||xact_commit, 'deadlocks='||deadlocks, 'temp_files='||temp_files, 'temp='||pg_size_pretty(temp_bytes), 'cache_hit='||round(100.0*blks_hit/nullif(blks_hit+blks_read,0),2) from pg_stat_database where datname='erp101'"
  echo "== redis"
  docker exec erp101-perf-redis-1 redis-cli info memory | grep -E 'used_memory_human|used_memory_peak_human|maxmemory_human|maxmemory_policy'
  docker exec erp101-perf-redis-1 redis-cli info stats | grep -E 'keyspace_hits|keyspace_misses|evicted_keys|total_commands'
  echo "== containers"
  for c in api postgres redis caddy; do docker inspect -f '{{.Name}} restarts={{.RestartCount}} oom={{.State.OOMKilled}}' erp101-perf-$c-1; done
  echo "== errors"
  echo "api 5xx=$(docker logs erp101-perf-api-1 --since "$START" 2>&1 | grep -cE 'responded 5[0-9]{2}')"
  echo "pg refusals=$(docker logs erp101-perf-postgres-1 --since "$START" 2>&1 | grep -cE 'connection slots|too many clients')"
} >"$OUT/after-run.txt" 2>&1
echo "== done $LABEL"
