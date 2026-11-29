#!/bin/sh
# After building the optimized stack: do the rewritten reads still answer exactly like the straightforward SQL on the
# large dataset, and is the new index used?   sh verify.sh
. "${ENVFILE:-$HOME/erp101-perf/.env}"
IP=$(docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' erp101-perf-caddy-1)
B=http://$IP/api/v1
pg() { docker exec erp101-perf-postgres-1 psql -X -U erp101 -d erp101 -tA -F'|' -c "$1" </dev/null; }
TOKEN=$(printf '{"email":"load10@factory.example","password":"%s"}' "$DEMO_PASSWORD" | curl -s -H 'Content-Type: application/json' --data-binary @- $B/auth/login | sed -n 's/.*"accessToken":"\([^"]*\)".*/\1/p')
get() { curl -s --max-time 300 -H "Authorization: Bearer $TOKEN" "$B/$1"; }
work=$(mktemp -d)

echo "== suppliers: requestCount from the API against the per-supplier definition"
get suppliers | python3 -c 'import json,sys; [print(s["id"]+"|"+str(s["requestCount"])) for s in json.load(sys.stdin)]' | sort >"$work/api"
pg "with links as (
      select supplier_id, id request_id from procurement.purchase_requests where not is_deleted and supplier_id is not null
      union select c.supplier_id, c.request_id from procurement.supplier_contacts c join procurement.purchase_requests p on p.id=c.request_id where not c.is_deleted and not p.is_deleted
      union select q.supplier_id, q.request_id from procurement.supplier_quotes q join procurement.purchase_requests p on p.id=q.request_id where not q.is_deleted and not p.is_deleted)
    select s.id, count(distinct l.request_id) from procurement.suppliers s left join links l on l.supplier_id=s.id where not s.is_deleted group by s.id" | sort >"$work/sql"
echo "  api rows=$(wc -l <"$work/api") sql rows=$(wc -l <"$work/sql") differences=$(diff "$work/api" "$work/sql" | grep -c '^[<>]') requests counted=$(awk -F'|' '{s+=$2} END {print s}' "$work/api")"
echo "  50 random suppliers against the old correlated definition (differences):"
pg "select s.id, (select count(*) from procurement.purchase_requests p where not p.is_deleted and (p.supplier_id=s.id
      or exists (select 1 from procurement.supplier_contacts c where c.request_id=p.id and c.supplier_id=s.id and not c.is_deleted)
      or exists (select 1 from procurement.supplier_quotes q where q.request_id=p.id and q.supplier_id=s.id and not q.is_deleted)))
    from procurement.suppliers s where not s.is_deleted order by md5(s.id::text) limit 50" | sort >"$work/old"
echo "  $(comm -23 "$work/old" "$work/api" | wc -l)"

echo "== materials: page totals per level add up, and the filter agrees with each card's level"
all=$(get 'materials?pageSize=1' | python3 -c 'import json,sys; print(json.load(sys.stdin)["total"])')
sum=0
for level in empty low ok over; do
  get "materials?level=$level&pageSize=200" >"$work/level.json"
  line=$(python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); print(d["total"], sum(1 for m in d["items"] if m["level"]!=sys.argv[2]))' "$work/level.json" $level)
  echo "  $level total=${line% *} wrong-level-on-first-page=${line#* }"
  sum=$((sum + ${line% *}))
done
echo "  sum of levels=$sum all cards=$all"

echo "== stock movements: the newest page matches a plain ORDER BY"
get 'stock/movements?pageSize=50' | python3 -c 'import json,sys; [print(m["date"]+" "+m["at"][:19]) for m in json.load(sys.stdin)["items"]]' >"$work/api"
pg "select date||' '||to_char(at at time zone 'utc','YYYY-MM-DD\"T\"HH24:MI:SS') from inventory.stock_movements where not is_deleted order by date desc, at desc limit 50" >"$work/sql"
echo "  differences=$(diff "$work/api" "$work/sql" | grep -c '^[<>]')"
pg "explain select * from inventory.stock_movements where not is_deleted order by date desc, at desc limit 50" | sed 's/^/  /' | head -3
rm -rf "$work"
