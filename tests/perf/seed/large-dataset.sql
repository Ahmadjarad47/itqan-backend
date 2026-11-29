-- Large, realistic dataset for load tests. Run once on top of the demo seed (SEED_DEMO=true), never on real data.
--   psql -v ON_ERROR_STOP=1 -v scale=1 -f large-dataset.sql
-- At scale 1: 2k employees, 500 projects, 200k BOM nodes, 50k materials, 2M stock movements, 5k suppliers,
-- 100k purchase requests (1M stages), 20k requisitions, 300k tasks, 1M audit rows.
-- Ids are md5(kind || n), so a re-run on a fresh database gives the same data and relations are easy to compute.
\if :{?scale}
\else
  \set scale 1
\endif
\timing on
SET synchronous_commit = off;
SELECT setseed(0.42);

SELECT (2000 * :scale)::int AS n_emp, (500 * :scale)::int AS n_prj, 400 AS n_nodes, (50000 * :scale)::int AS n_mat,
       40 AS n_moves, (5000 * :scale)::int AS n_sup, (100000 * :scale)::int AS n_pur, (20000 * :scale)::int AS n_req,
       (300000 * :scale)::int AS n_task, (1000000 * :scale)::int AS n_audit \gset

DO $$ BEGIN
  IF EXISTS (SELECT 1 FROM org.projects WHERE code LIKE 'LP-%') THEN
    RAISE EXCEPTION 'The large dataset is already loaded.';
  END IF;
END $$;

-- All or nothing: a failed run leaves the database as it was.
BEGIN;

CREATE FUNCTION pg_temp.id(kind text, n bigint) RETURNS uuid LANGUAGE sql IMMUTABLE AS $$ SELECT md5(kind || ':' || n)::uuid $$;
CREATE FUNCTION pg_temp.pick(items anyarray, n bigint) RETURNS anyelement LANGUAGE sql IMMUTABLE AS
  $$ SELECT items[1 + (n % array_length(items, 1))::int] $$;

CREATE TEMP TABLE ref AS SELECT
  (SELECT array_agg(id ORDER BY id) FROM people.departments)      AS departments,
  (SELECT array_agg(id ORDER BY code) FROM inventory.warehouses)  AS warehouses,
  (SELECT array_agg(id ORDER BY code) FROM inventory.catalog_options WHERE list = 'category') AS categories,
  (SELECT array_agg(id ORDER BY code) FROM inventory.catalog_options WHERE list = 'nature')   AS natures;

-- Employees. The password hash is copied from a demo account, so they all sign in with the demo password.
-- The role follows the same 20-slot mix as tests/perf/lib/journeys.js: employee n has the role of slot (n-1) % 20.
INSERT INTO people.employees (id, name, title, department_id, role_id, is_active, must_change_password, created_at,
  user_name, normalized_user_name, email, normalized_email, email_confirmed, password_hash, security_stamp, concurrency_stamp,
  lockout_enabled, access_failed_count)
SELECT pg_temp.id('emp', n), 'موظف ' || n, 'اختبار حمل', pg_temp.pick(r.departments, n),
  ('01970000-0000-7000-8000-00000000000' || (ARRAY[4,2,2,2,2,3,3,3,3,1,1,5,5,6,6,4,4,4,4,4])[1 + ((n - 1) % 20)])::uuid,
  true, false, now() - interval '2 years', 'load' || n || '@factory.example', upper('load' || n || '@factory.example'),
  'load' || n || '@factory.example', upper('load' || n || '@factory.example'), true,
  d.password_hash, upper(md5('stamp' || n)), pg_temp.id('cstamp', n)::text, true, 0
FROM generate_series(1, :n_emp) n, ref r, (SELECT password_hash FROM people.employees WHERE email = 'u-eng@factory.example') d;

INSERT INTO org.programs (id, code, name, description, created_at, is_deleted)
SELECT pg_temp.id('prg', n), 'LPG-' || n, 'برنامج ' || n, '', now() - interval '3 years', false FROM generate_series(1, 20) n;

INSERT INTO org.projects (id, code, name, customer, program_id, production_quantity, due_date, status, created_at, is_deleted)
SELECT pg_temp.id('prj', n), 'LP-' || lpad(n::text, 5, '0'), 'خط إنتاج صناعي رقم ' || n, 'زبون ' || (n % 120),
  pg_temp.id('prg', 1 + n % 20), 1 + n % 12, current_date + (n % 700) - 200,
  (ARRAY['active','active','active','planning','on-hold','completed','completed','active'])[1 + n % 8],
  now() - (n % 1000) * interval '1 day', false
FROM generate_series(1, :n_prj) n;

-- One tree per project: node 1 is the root, node k hangs under node (k-2)/6+1 (six children per node, depth 4-5).
INSERT INTO bom.nodes (id, project_id, parent_id, code, name, description, discipline, quantity, unit, decision,
  purchase_unit_price, created_at, materials_revision, custom_fields, is_deleted)
SELECT pg_temp.id('node', (p - 1) * :n_nodes::bigint + k), pg_temp.id('prj', p),
  CASE WHEN k > 1 THEN pg_temp.id('node', (p - 1) * :n_nodes::bigint + (k - 2) / 6 + 1) END,
  'LP-' || lpad(p::text, 5, '0') || CASE WHEN k > 1 THEN '-' || lpad(k::text, 4, '0') ELSE '' END,
  CASE WHEN k = 1 THEN 'المنتج النهائي ' || p ELSE (ARRAY['محور','هيكل','غطاء','لوحة تحكم','حساس','صمام','محرك','قاعدة'])[1 + k % 8] || ' ' || k END,
  'قطعة ضمن شجرة المنتج', (ARRAY['mechanical','mechanical','mechanical','electrical','electronic','pneumatic','hydraulic','software','other'])[1 + k % 9],
  1 + k % 8, (ARRAY['pcs','pcs','pcs','kg','m','set'])[1 + k % 6],
  CASE WHEN k = 1 OR k <= 66 THEN 'make' WHEN k % 3 = 0 THEN 'make' WHEN k % 17 = 0 THEN NULL ELSE 'buy' END,
  CASE WHEN k > 66 AND k % 3 <> 0 AND k % 17 <> 0 THEN round((random() * 500 + 1)::numeric, 2) END,
  now() - (p % 1000) * interval '1 day', 0, '{}'::jsonb, false
FROM generate_series(1, :n_prj) p, generate_series(1, :n_nodes) k;

INSERT INTO inventory.materials (id, code, name, kind, unit, min_stock, max_stock, category_id, nature_id, cost_method,
  margin_type, margin_value, notes, unit_cost, stock_revision, created_at, custom_fields, is_deleted)
SELECT pg_temp.id('mat', n), 'LM-' || lpad(n::text, 6, '0'),
  (ARRAY['صاج فولاذي','بولت','رولمان','كابل','حساس تقارب','صمام هوائي','دهان إيبوكسي','قضيب ألمنيوم'])[1 + n % 8] || ' قياس ' || n,
  (ARRAY['raw','consumable','purchased'])[1 + n % 3], (ARRAY['pcs','kg','m','m2','l','set','pack'])[1 + n % 7],
  -- About 4% of the cards end below their minimum or above their maximum, so the dashboard has a realistic number of alerts.
  CASE WHEN n % 50 = 0 THEN 100000 ELSE 20 + n % 200 END, CASE WHEN n % 50 = 0 THEN 0 WHEN n % 49 = 0 THEN 400 WHEN n % 2 = 0 THEN 100000 ELSE 0 END,
  pg_temp.pick(r.categories, n), pg_temp.pick(r.natures, n), (ARRAY['fifo','average'])[1 + n % 2], 'percent', 15, '',
  round((random() * 90 + 1)::numeric, 4), :n_moves, now() - interval '2 years', '{}'::jsonb, false
FROM generate_series(1, :n_mat) n, ref r;

-- 40 movements per material over about 3 years: 24 receipts of 100-200 and 16 issues of 10-90, so a balance never goes negative
-- in total. Each material lives in one warehouse (with a second one for every tenth card).
INSERT INTO inventory.stock_movements (id, material_id, type, quantity, date, at, warehouse_id, unit_cost, source,
  document_no, reference, expiry_date, created_at, is_deleted)
SELECT pg_temp.id('mov', (m - 1) * :n_moves::bigint + k), pg_temp.id('mat', m),
  CASE WHEN k % 5 IN (1, 2, 3) THEN 'receipt' WHEN k % 10 = 0 THEN 'consumption' ELSE 'issue' END,
  CASE WHEN k % 5 IN (1, 2, 3) THEN 100 + (m + k) % 101 ELSE -(10 + (m * 7 + k) % 81) END,
  d.day, d.day::timestamptz + ((m + k) % 36000) * interval '1 second',
  pg_temp.pick(r.warehouses, CASE WHEN m % 10 = 0 AND k > 20 THEN m + 1 ELSE m END), round((random() * 90 + 1)::numeric, 4),
  CASE WHEN k % 5 IN (1, 2, 3) THEN 'invoice' END, CASE WHEN k % 5 IN (1, 2, 3) THEN 'INV-' || m || '-' || k ELSE '' END, '',
  CASE WHEN m % 40 = 0 AND k % 5 = 1 THEN d.day + 365 + (k * 9) % 400 END, d.day::timestamptz, false
FROM generate_series(1, :n_mat) m, generate_series(1, :n_moves) k, ref r,
  LATERAL (SELECT current_date - ((:n_moves - k) * 27 + (m % 25)) AS day) d;

-- Balances per card and warehouse are exactly the sum of the movements (floored at 0 for the cards split over two warehouses).
INSERT INTO inventory.stock_locations (id, material_id, warehouse_id, quantity, is_deleted)
SELECT md5('loc:' || material_id || warehouse_id)::uuid, material_id, warehouse_id, greatest(sum(quantity), 0), false
FROM inventory.stock_movements WHERE material_id IN (SELECT id FROM inventory.materials WHERE code LIKE 'LM-%')
GROUP BY material_id, warehouse_id;

INSERT INTO bom.node_materials (id, node_id, material_id, quantity, is_deleted)
SELECT pg_temp.id('nm', n), pg_temp.id('node', n), pg_temp.id('mat', 1 + (n * 13) % :n_mat), 1 + n % 5, false
FROM generate_series(1, :n_prj * :n_nodes) n WHERE n % 2 = 0;

INSERT INTO procurement.suppliers (id, name, category, rating, contact_person, phone, email, city, created_at, custom_fields, is_deleted)
SELECT pg_temp.id('sup', n), 'شركة التوريد ' || lpad(n::text, 5, '0'), (ARRAY['معادن','كهرباء','هيدروليك','دهانات','أدوات'])[1 + n % 5],
  1 + n % 5, 'مندوب ' || n, '+963 11 ' || (1000000 + n), 'sales' || n || '@supplier.example',
  (ARRAY['دمشق','حلب','حمص','اللاذقية','حماة'])[1 + n % 5], now() - interval '2 years', '{}'::jsonb, false
FROM generate_series(1, :n_sup) n;

-- Purchase requests: the first 60% belong to BOM nodes (one request per node), the rest resupply a material card.
-- done = how many of the 10 stages are finished; about 70% are completed.
CREATE TEMP TABLE pur AS
SELECT n, pg_temp.id('pur', n) AS id, CASE WHEN n % 10 < 7 THEN 10 ELSE (n / 10) % 10 END AS done,
  current_date - ((:n_pur - n) % 1000) - 5 AS opened
FROM generate_series(1, :n_pur) n;

INSERT INTO procurement.purchase_requests (id, number, title, project_id, node_id, material_id, warehouse_id, quantity, unit,
  priority, supplier_id, unit_price, eta, corrective_action, mcdm, revision, created_at, custom_fields, is_deleted)
SELECT u.id, 'PR-' || extract(year FROM u.opened)::int || '-L' || lpad(u.n::text, 6, '0'), 'طلب توريد ' || u.n,
  CASE WHEN u.n <= :n_pur * 6 / 10 THEN pg_temp.id('prj', 1 + (u.n * 3 - 1) / :n_nodes) END,
  CASE WHEN u.n <= :n_pur * 6 / 10 THEN pg_temp.id('node', u.n * 3) END,
  CASE WHEN u.n > :n_pur * 6 / 10 THEN pg_temp.id('mat', 1 + u.n % :n_mat) END, pg_temp.pick(r.warehouses, u.n),
  1 + u.n % 200, 'pcs', (ARRAY['normal','normal','normal','high','urgent'])[1 + u.n % 5],
  CASE WHEN u.done >= 5 THEN pg_temp.id('sup', 1 + u.n % :n_sup) END, CASE WHEN u.done >= 5 THEN 1 + u.n % 700 END,
  CASE WHEN u.done >= 6 THEN u.opened + 30 END, '', t.mcdm, 1, u.opened::timestamptz, '{}'::jsonb, false
FROM pur u, ref r,
  (SELECT mcdm FROM procurement.purchase_requests p WHERE mcdm -> 'scores' = '{}'::jsonb LIMIT 1) t;

INSERT INTO procurement.purchase_stages (id, request_id, key, position, done, date, note, is_deleted)
SELECT md5('stg:' || u.n || ':' || s.pos)::uuid, u.id, s.key, s.pos, s.pos <= u.done,
  CASE WHEN s.pos <= u.done THEN u.opened + s.pos::int END, '', false
FROM pur u, unnest(ARRAY['technical-info','market-research','rfq-sent','options-presented','mcdm-decision','po-created',
  'lead-time','delivered','quality-control','warehouse-receipt']) WITH ORDINALITY AS s(key, pos);

INSERT INTO procurement.supplier_contacts (id, request_id, supplier_id, contacted_at, channel, note, replied, is_deleted)
SELECT md5('con:' || u.n || ':' || k)::uuid, u.id, pg_temp.id('sup', 1 + (u.n + k * 17) % :n_sup), u.opened + 3, 'email', '', u.done >= 4, false
FROM pur u, generate_series(1, 2) k WHERE u.done >= 3;

INSERT INTO procurement.supplier_quotes (id, request_id, supplier_id, unit_price, lead_time_days, shipping_cost, payment_terms,
  warranty, channel, note, is_deleted)
SELECT md5('quo:' || u.n || ':' || k)::uuid, u.id, pg_temp.id('sup', 1 + (u.n + k * 17) % :n_sup), 1 + (u.n * k) % 700, 7 + u.n % 30,
  u.n % 50, '30 يوم', 'سنة', 'email', '', false
FROM pur u, generate_series(1, 2) k WHERE u.done >= 4;

-- Requisitions: mostly delivered, a small open backlog (some of it overdue).
INSERT INTO inventory.requisitions (id, number, origin, department_id, requester, request_date, due_date, warehouse_id, status,
  notes, delivered_at, lines_revision, created_at, is_deleted)
SELECT pg_temp.id('rqs', n), 'REQ-L' || lpad(n::text, 6, '0'), 'system', pg_temp.pick(r.departments, n), '', d.day, d.day + 10,
  pg_temp.pick(r.warehouses, n),
  CASE WHEN n % 100 = 0 THEN 'new' WHEN n % 101 = 0 THEN 'preparing' WHEN n % 20 = 0 THEN 'cancelled' ELSE 'delivered' END,
  '', CASE WHEN n % 100 <> 0 AND n % 101 <> 0 AND n % 20 <> 0 THEN (d.day + 5)::timestamptz END, 1, d.day::timestamptz, false
FROM generate_series(1, :n_req) n, ref r, LATERAL (SELECT current_date - ((:n_req - n) % 900) AS day) d;

INSERT INTO inventory.requisition_lines (id, requisition_id, material_id, quantity, note, is_deleted)
SELECT md5('rql:' || n || ':' || k)::uuid, pg_temp.id('rqs', n), pg_temp.id('mat', 1 + (n * 7 + k) % :n_mat), 1 + (n + k) % 20, '', false
FROM generate_series(1, :n_req) n, generate_series(1, 3) k;

-- Tasks: spread over all load employees, 85% finished and archived, 5% soft-deleted.
INSERT INTO tasks.tasks (id, number, kind, project_id, title, description, department_id, assignee_id, created_by_id, start_date,
  end_date, notes, status, archived, seen_by_assignee, reject_note, target_quantity, revision, created_at, is_deleted, deleted_at)
SELECT pg_temp.id('tsk', n), 'TSK-L' || lpad(n::text, 7, '0'), 'custom', pg_temp.id('prj', 1 + n % :n_prj), 'مهمة إنتاج ' || n,
  'تنفيذ العملية حسب المخطط المعتمد', e.department_id, e.id, pg_temp.id('emp', 2), d.day, d.day + 1 + (n % 9)::int, '',
  CASE WHEN a.old THEN 'completed' ELSE (ARRAY['sent','accepted','active','active','completed'])[1 + (n % 5)::int] END,
  a.old, true, '', 1 + n % 20, 2, d.day::timestamptz, n % 20 = 7, CASE WHEN n % 20 = 7 THEN d.day::timestamptz END
FROM generate_series(1, :n_task) n
JOIN people.employees e ON e.id = pg_temp.id('emp', 1 + n % :n_emp),
  LATERAL (SELECT current_date - ((:n_task - n) % 900)::int AS day, n % 100 >= 15 AS old) d(day, old),
  LATERAL (SELECT d.old) a(old);

INSERT INTO tasks.task_progress (id, task_id, at, completed_quantity, quality_ok, note, is_deleted)
SELECT pg_temp.id('tpr', n), pg_temp.id('tsk', n), now() - ((:n_task - n) % 900) * interval '1 day', 1, true, '', false
FROM generate_series(1, :n_task) n WHERE n % 3 = 0;

INSERT INTO public.audit_log (id, entity, entity_id, action, after, user_id, at)
SELECT gen_random_uuid(), (ARRAY['tasks.tasks','inventory.stock_movements','bom.nodes','procurement.purchase_requests'])[1 + n % 4],
  pg_temp.id('tsk', 1 + n % :n_task), (ARRAY['Insert','Update','Update'])[1 + n % 3], jsonb_build_object('status', 'active', 'revision', n % 20),
  pg_temp.id('emp', 1 + n % :n_emp), now() - (n % 900) * interval '1 day'
FROM generate_series(1, :n_audit) n;

COMMIT;

VACUUM (ANALYZE);

SELECT t AS table, to_char(c, 'FM999,999,999') AS rows FROM (VALUES
  ('employees', (SELECT count(*) FROM people.employees)), ('projects', (SELECT count(*) FROM org.projects)),
  ('bom nodes', (SELECT count(*) FROM bom.nodes)), ('materials', (SELECT count(*) FROM inventory.materials)),
  ('stock movements', (SELECT count(*) FROM inventory.stock_movements)), ('stock locations', (SELECT count(*) FROM inventory.stock_locations)),
  ('suppliers', (SELECT count(*) FROM procurement.suppliers)), ('purchase requests', (SELECT count(*) FROM procurement.purchase_requests)),
  ('purchase stages', (SELECT count(*) FROM procurement.purchase_stages)), ('requisitions', (SELECT count(*) FROM inventory.requisitions)),
  ('tasks', (SELECT count(*) FROM tasks.tasks)), ('audit log', (SELECT count(*) FROM public.audit_log))) v(t, c);
SELECT pg_size_pretty(pg_database_size(current_database())) AS database_size;
-- Balances must match the movements, and nothing may point at a missing row (foreign keys already guarantee the latter).
SELECT count(*) AS cards_with_negative_total FROM (
  SELECT material_id FROM inventory.stock_movements GROUP BY material_id HAVING sum(quantity) < 0) x;
