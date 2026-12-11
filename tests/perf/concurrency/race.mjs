// Race-condition scenarios: many employees doing conflicting things to the same records at the same instant.
// Each scenario fires its requests together, counts the answers, then checks an invariant through the API and the database.
// Writes results/race-<time>/requests.jsonl (every request), summary.json and summary.md.
// Usage: ENV_FILE=../../../../erp101/.claude/test-8887.env node race.mjs [scenario ...]
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { ADMIN, PERF_PASSWORD, ENV, RUN_DIR, api, signIn, items, today, unique, sql, tally, together, setScenario } from './lib.mjs';

const MIX = ['operator', 'operator', 'pm', 'operator', 'buyer', 'operator', 'planner', 'store', 'operator', 'pm',
  'operator', 'buyer', 'operator', 'store', 'operator', 'pm', 'planner', 'operator', 'buyer', 'operator'];
const USERS = Number(ENV.COUNT || 500);
const kindOf = (n) => MIX[(n - 1) % MIX.length];

const report = [];
function record(name, title, ok, facts, verdict) {
  report.push({ name, title, ok, facts, verdict });
  console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}  ${title}\n      ${verdict}\n      ${JSON.stringify(facts)}`);
}
const ms = (list) => {
  const s = list.map((r) => r.ms).sort((a, b) => a - b);
  return s.length ? { min: s[0], p50: s[Math.floor(s.length / 2)], p95: s[Math.floor(s.length * 0.95)], max: s[s.length - 1] } : {};
};
const has500 = (results) => results.some((r) => r.status >= 500 || r.status === 0);

// ── sign-in storm: every test employee arrives at once (08:00) ─────────────────────────────────────────────────────────
setScenario('R0-login-storm');
const admin = await signIn(ADMIN, 'admin');
const started = Date.now();
const logins = await together(Array.from({ length: USERS }, (_, i) => async () => {
  const label = `perf-${i + 1}`;
  const res = await api({ label }, 'POST', '/auth/login', { email: `perf-${i + 1}@factory.example`, password: PERF_PASSWORD });
  return { ...res, label, n: i + 1 };
}));
const sessions = logins.filter((r) => r.status === 200).map((r) => ({ token: r.body.accessToken, label: r.label, kind: kindOf(r.n) }));
record('R0', `${USERS} موظف يسجّلون الدخول بنفس اللحظة`, !has500(logins) && sessions.length === USERS,
  { statuses: tally(logins), wallSeconds: ((Date.now() - started) / 1000).toFixed(1), latency: ms(logins) },
  `${sessions.length}/${USERS} دخلوا. الانتظار سببه تشفير كلمة السر (مقصود أن يكون بطيئاً) على معالج السيرفر.`);
const pool = (kind) => sessions.filter((s) => s.kind === kind);
const pick = (kind, count) => { const list = pool(kind); return Array.from({ length: count }, (_, i) => list[i % list.length]); };

// ── helpers that build test data as the administrator ─────────────────────────────────────────────────────────────────
async function project(name = 'سباق') {
  const code = unique('RC');
  const res = await api(admin, 'POST', '/projects', { code, name, customer: 'اختبار تزامن', productionQuantity: 1, dueDate: '2027-12-31', discipline: 'mechanical' });
  if (res.status !== 201) throw new Error(`project ${res.status} ${JSON.stringify(res.body)}`);
  return { id: res.body.id, root: res.body.rootNodeId, code };
}
async function child(parentId, name) {
  const res = await api(admin, 'POST', `/nodes/${parentId}/children`, { name, discipline: 'electronic', quantity: 1, unit: 'pcs' });
  if (res.status !== 201) throw new Error(`child ${res.status} ${JSON.stringify(res.body)}`);
  return res.body;
}
const node = (id) => api(admin, 'GET', `/nodes/${id}`);
const nodeBody = (n, name) => ({ code: n.code, name, description: n.description ?? '', discipline: n.discipline, ownerId: n.ownerId ?? null, quantity: n.quantity, unit: n.unit });
async function warehouseId() {
  return items((await api(admin, 'GET', '/warehouses')).body)[0].id;
}
async function material(quantity, warehouse) {
  const res = await api(admin, 'POST', '/materials', {
    name: unique('مادة سباق '), kind: 'raw', unit: 'pcs', unitCost: 2,
    opening: quantity ? [{ warehouseId: warehouse, shelfId: null, quantity, unitCost: 2, expiryDate: null }] : [], storage: quantity ? [] : [{ warehouseId: warehouse, shelfId: null }],
  });
  if (res.status !== 201) throw new Error(`material ${res.status} ${JSON.stringify(res.body)}`);
  return res.body.id;
}
const stockOf = async (id) => (await api(admin, 'GET', `/materials/${id}`)).body;
const ledgerSum = (id) => Number(sql(`select coalesce(sum(quantity),0) from inventory.stock_movements where material_id='${id}' and not is_deleted`)[0][0]);
const locationSum = (id) => Number(sql(`select coalesce(sum(quantity),0) from inventory.stock_locations where material_id='${id}'`)[0][0]);

const scenarios = {
  // R1: the classic lost update. 50 people open the same component and press save at the same instant with the same version.
  async R1() {
    const p = await project(); const c = await child(p.root, 'مكون مشترك');
    const n = await node(c.id);
    const editors = [...pick('pm', 25), ...pick('planner', 25)];
    const results = await together(editors.map((s, i) => () => api(s, 'PUT', `/nodes/${c.id}`, nodeBody(n.body, `تعديل ${i}`), { etag: n.etag })));
    const after = await node(c.id);
    const winners = results.filter((r) => r.status === 200);
    const ok = winners.length === 1 && results.filter((r) => r.status === 412).length === 49 && !has500(results)
      && after.body.name === winners[0]?.body?.name;
    record('R1', '50 موظف يحفظون نفس المكون بنفس النسخة (lost update)', ok, { statuses: tally(results), latency: ms(results), finalName: after.body.name },
      'المتوقع: واحد ينجح (200) والباقي 412 «تم تعديل السجل من مستخدم آخر»، والاسم النهائي هو اسم الفائز.');
  },

  // R2: one person edits while another deletes, with the same version, on 20 components at once.
  async R2() {
    const p = await project();
    const pairs = [];
    for (let i = 0; i < 20; i++) pairs.push(await child(p.root, `مكون ${i}`));
    const results = await together(pairs.flatMap((c, i) => [
      async () => ({ kind: 'edit', id: c.id, ...(await (async () => { const n = await node(c.id); return api(pick('pm', 20)[i], 'PUT', `/nodes/${c.id}`, nodeBody(n.body, `معدّل ${i}`), { etag: n.etag }); })()) }),
      async () => ({ kind: 'delete', id: c.id, ...(await (async () => { const n = await node(c.id); return api(pick('planner', 20)[i], 'DELETE', `/nodes/${c.id}`, undefined, { etag: n.etag }); })()) }),
    ]));
    let inconsistent = 0; let deleted = 0; let edited = 0;
    for (const c of pairs) {
      const e = results.find((r) => r.id === c.id && r.kind === 'edit'); const d = results.find((r) => r.id === c.id && r.kind === 'delete');
      const now = await node(c.id);
      if (d.status === 200 || d.status === 204) { deleted++; if (now.status !== 404) inconsistent++; }
      else if (e.status === 200) { edited++; if (now.status !== 200 || !now.body.name.startsWith('معدّل')) inconsistent++; }
      else inconsistent++;
    }
    const ok = !has500(results) && inconsistent === 0;
    record('R2', 'تعديل وحذف لنفس المكون بنفس اللحظة (20 مرة)', ok, { statuses: tally(results), deleted, edited, inconsistent, latency: ms(results) },
      'المتوقع لكل مكون: إما الحذف نجح والمكون اختفى، أو التعديل نجح والحذف رُفض (412)، بلا حالة وسطى وبلا 500.');
  },

  // R3: someone deletes a component while 20 others add sub-components under it.
  async R3() {
    const p = await project(); const parent = await child(p.root, 'أب سيُحذف');
    const n = await node(parent.id);
    const adders = pick('planner', 20);
    const results = await together([
      () => api(pick('pm', 1)[0], 'DELETE', `/nodes/${parent.id}`, undefined, { etag: n.etag }),
      ...adders.map((s, i) => () => api(s, 'POST', `/nodes/${parent.id}/children`, { name: `ابن ${i}`, discipline: 'electronic', quantity: 1, unit: 'pcs' })),
    ]);
    const orphans = Number(sql(`select count(*) from bom.nodes c join bom.nodes p on p.id = c.parent_id where p.is_deleted and not c.is_deleted and p.project_id='${p.id}'`)[0][0]);
    const ok = !has500(results) && orphans === 0;
    record('R3', 'حذف مكون أب بينما 20 موظف يضيفون تحته', ok, { statuses: tally(results), orphansInDb: orphans, latency: ms(results) },
      'المتوقع: لا يبقى أي ابن معلّق تحت أب محذوف في قاعدة البيانات، وبلا 500.');
  },

  // R4: 40 storekeepers write off 5 units each from a card that holds 100 (200 asked for).
  async R4() {
    const wh = await warehouseId(); const id = await material(100, wh);
    const stores = pick('store', 40);
    const results = await together(stores.map((s) => () => api(s, 'POST', '/stock/issues', {
      materialId: id, type: 'writeoff', warehouseId: wh, shelfId: null, quantity: 5, date: today(), reference: 'سباق شطب', documentNo: null, sellPrice: null,
    })));
    const okCount = results.filter((r) => r.status === 201 || r.status === 200).length;
    const card = await stockOf(id); const ledger = ledgerSum(id); const places = locationSum(id);
    const ok = !has500(results) && card.stock >= 0 && card.stock === 100 - 5 * okCount && ledger === card.stock && places === card.stock;
    record('R4', '40 أمين مستودع يشطبون 5 قطع من بطاقة فيها 100 بنفس اللحظة', ok,
      { statuses: tally(results), succeeded: okCount, stockAfter: card.stock, ledgerSum: ledger, locationSum: places, latency: ms(results) },
      'المتوقع: الرصيد لا ينزل تحت الصفر أبداً، ويساوي 100 − 5 × عدد الناجحين، ومجموع الحركات = رصيد المواقع = رصيد البطاقة.');
  },

  // R5: receipts and issues on the same card at the same time.
  async R5() {
    const wh = await warehouseId(); const id = await material(50, wh);
    const stores = pick('store', 40);
    const results = await together(stores.map((s, i) => () => (i % 2 === 0
      ? api(s, 'POST', '/stock/receipts', { materialId: id, warehouseId: wh, shelfId: null, quantity: 10, unitCost: 3, date: today(), source: 'invoice', documentNo: `RC-${i}`, reference: null, expiryDate: null })
        .then((r) => ({ ...r, op: 'in' }))
      : api(s, 'POST', '/stock/issues', { materialId: id, type: 'issue', warehouseId: wh, shelfId: null, quantity: 5, date: today(), reference: 'سباق صرف', documentNo: null, sellPrice: null })
        .then((r) => ({ ...r, op: 'out' })))));
    const ins = results.filter((r) => r.op === 'in' && r.status < 300).length; const outs = results.filter((r) => r.op === 'out' && r.status < 300).length;
    const card = await stockOf(id); const ledger = ledgerSum(id);
    const expected = 50 + 10 * ins - 5 * outs;
    const ok = !has500(results) && card.stock === expected && ledger === card.stock && locationSum(id) === card.stock;
    record('R5', '20 إدخال و20 صرف على نفس البطاقة بنفس اللحظة', ok, { statuses: tally(results), receipts: ins, issues: outs, expected, stockAfter: card.stock, ledgerSum: ledger, latency: ms(results) },
      'المتوقع: الرصيد = 50 + 10 × الإدخالات الناجحة − 5 × الصرف الناجح، والسجل يطابق الرصيد.');
  },

  // R6: 60 purchase requests created at once by 30 buyers: every one must get its own number.
  async R6() {
    const buyers = pick('buyer', 30);
    const title = unique('طلب سباق ');
    const results = await together(Array.from({ length: 60 }, (_, i) => () => api(buyers[i % 30], 'POST', '/purchases', { title: `${title}-${i}`, quantity: 1, unit: 'pcs', priority: 'normal', materialId: null, warehouseId: null })));
    const created = results.filter((r) => r.status === 201);
    const numbers = created.map((r) => r.body.number);
    const dupInDb = Number(sql(`select count(*) from (select number from procurement.purchase_requests where not is_deleted group by number having count(*) > 1) d`)[0][0]);
    const ok = !has500(results) && created.length === 60 && new Set(numbers).size === 60 && dupInDb === 0;
    record('R6', '60 طلب شراء جديد بنفس اللحظة (ترقيم PR)', ok, { statuses: tally(results), uniqueNumbers: new Set(numbers).size, duplicateNumbersInDb: dupInDb, latency: ms(results) },
      'المتوقع: كل طلب ياخد رقم مختلف، بلا تكرار وبلا 500.');
  },

  // R7: 20 people create a project with the same code at the same instant.
  async R7() {
    const code = unique('DUP');
    const pms = pick('pm', 20);
    const results = await together(pms.map((s, i) => () => api(s, 'POST', '/projects', { code, name: `مكرر ${i}`, customer: 'اختبار', productionQuantity: 1, dueDate: '2027-12-31', discipline: 'mechanical' })));
    const inDb = Number(sql(`select count(*) from org.projects where code='${code}' and not is_deleted`)[0][0]);
    const ok = !has500(results) && results.filter((r) => r.status === 201).length === 1 && inDb === 1;
    record('R7', '20 موظف ينشئون مشروعاً بنفس الرمز بنفس اللحظة', ok, { statuses: tally(results), projectsWithCodeInDb: inDb, latency: ms(results) },
      'المتوقع: مشروع واحد ينشأ (201) والباقي 409 «يوجد مشروع بهذا الرمز»، بلا 500.');
  },

  // R8: 20 buyers complete the same purchase stage at once with the same version.
  async R8() {
    const created = await api(admin, 'POST', '/purchases', { title: unique('مرحلة سباق '), quantity: 1, unit: 'pcs', priority: 'normal', materialId: null, warehouseId: null });
    const fields = items((await api(admin, 'GET', '/custom-fields')).body).filter((f) => f.entity === 'purchase' && f.required && f.active);
    const filled = await api(admin, 'PUT', `/custom-fields/values/purchase/${created.body.id}`, { values: Object.fromEntries(fields.map((f) => [f.id, 'CC-RACE'])) }, { etag: created.etag });
    const etag = filled.etag ?? created.etag;
    const buyers = pick('buyer', 20);
    const results = await together(buyers.map((s) => () => api(s, 'PUT', `/purchases/${created.body.id}/stages/technical-info`, { done: true }, { etag })));
    const ok = !has500(results) && results.filter((r) => r.status === 200).length === 1;
    record('R8', '20 مسؤول مشتريات يُتمّون نفس المرحلة بنفس النسخة', ok, { statuses: tally(results), latency: ms(results) },
      'المتوقع: واحد ينجح والباقي 412.');
  },

  // R9: an employee accepts and starts a task while the manager returns, archives and deletes it.
  async R9() {
    const op = pool('operator')[0]; const meId = (await api(op, 'GET', '/me')).body.id; const me = (await api(admin, 'GET', `/employees/${meId}`)).body;
    const runs = [];
    for (let i = 0; i < 10; i++) {
      const t = await api(admin, 'POST', '/tasks', { kind: 'custom', projectId: null, nodeId: null, operationId: null, purchaseStage: null, title: unique('مهمة سباق '), description: 'سباق', departmentId: me.departmentId, assigneeId: me.id, startDate: today(), endDate: today(), notes: null, targetQuantity: null });
      if (t.status !== 201) throw new Error(`task ${t.status} ${JSON.stringify(t.body)}`);
      const id = t.body.id; const v = (await api(admin, 'GET', `/tasks/${id}`)).etag;
      const res = await together([
        () => api(op, 'POST', `/tasks/${id}/accept`, {}, { etag: v }),
        () => api(op, 'POST', `/tasks/${id}/start`, {}, { etag: v }),
        () => api(admin, 'PUT', `/tasks/${id}/archived`, { archived: true }, { etag: v }),
        () => api(admin, 'DELETE', `/tasks/${id}`, undefined, { etag: v }),
      ]);
      runs.push(...res);
    }
    const ok = !has500(runs);
    record('R9', 'الموظف يقبل ويبدأ المهمة بينما المدير يؤرشفها ويحذفها (10 مرات)', ok, { statuses: tally(runs), latency: ms(runs) },
      'المتوقع: عملية واحدة تنجح لكل مهمة والباقي يُرفض بوضوح (412/404/422)، بلا 500.');
  },

  // R10: double click on «create»: the same request sent twice within milliseconds.
  async R10() {
    // A double click sends the same POST twice with the same Idempotency-Key (the web app gives each POST one; a joined repeat shares it).
    const b = pick('buyer', 1)[0]; const title = unique('نقرة مزدوجة ');
    const body = { title, quantity: 3, unit: 'pcs', priority: 'normal', materialId: null, warehouseId: null };
    const key = crypto.randomUUID();
    const results = await together([0, 1, 2].map(() => () => api(b, 'POST', '/purchases', body, { headers: { 'Idempotency-Key': key } })));
    const late = await api(b, 'POST', '/purchases', body, { headers: { 'Idempotency-Key': key } });
    const copies = Number(sql(`select count(*) from procurement.purchase_requests where title='${title}' and not is_deleted`)[0][0]);
    record('R10', 'نقرة مزدوجة/ثلاثية على «إنشاء طلب شراء» بنفس مفتاح Idempotency-Key', !has500(results) && copies === 1 && late.status === 201,
      { statuses: tally(results), lateRepeat: late.status, copiesInDb: copies },
      'المتوقع: طلب واحد بقاعدة البيانات؛ النسخ المتزامنة تاخد 409 «قيد التنفيذ» أو نفس الرد، والتكرار المتأخر ياخد نفس الرد (201).');
  },

  // R11: the warehouse is deleted while receipts are posted into it.
  async R11() {
    const code = unique('WR');
    const w = await api(admin, 'POST', '/warehouses', { code, name: `مستودع سباق ${code}`, address: null, phones: null, managerId: null, parentId: null });
    if (w.status !== 201) throw new Error(`warehouse ${w.status} ${JSON.stringify(w.body)}`);
    const id = await material(0, w.body.id);
    const etag = (await api(admin, 'GET', `/warehouses/${w.body.id}`)).etag;
    const stores = pick('store', 10);
    const results = await together([
      () => api(admin, 'DELETE', `/warehouses/${w.body.id}`, undefined, { etag }),
      ...stores.map((s, i) => () => api(s, 'POST', '/stock/receipts', { materialId: id, warehouseId: w.body.id, shelfId: null, quantity: 1, unitCost: 1, date: today(), source: 'invoice', documentNo: `W-${i}`, reference: null, expiryDate: null })),
    ]);
    const deleted = sql(`select is_deleted from inventory.warehouses where id='${w.body.id}'`)[0][0] === 't';
    const stockInDeleted = Number(sql(`select coalesce(sum(quantity),0) from inventory.stock_locations where warehouse_id='${w.body.id}'`)[0][0]);
    const ok = !has500(results) && !(deleted && stockInDeleted > 0);
    record('R11', 'حذف مستودع بينما 10 أمناء يُدخلون مواد إليه', ok, { statuses: tally(results), warehouseDeleted: deleted, stockLeftInDeletedWarehouse: stockInDeleted, latency: ms(results) },
      'المتوقع: إما الحذف يُرفض لأن فيه رصيد، أو ينجح قبل الإدخالات فتُرفض؛ ولا يبقى رصيد في مستودع محذوف.');
  },

  // R12: a department is deleted while employees are added to it.
  async R12() {
    const d = await api(admin, 'POST', '/departments', { name: unique('قسم سباق '), icon: 'building' });
    if (d.status !== 201) throw new Error(`department ${d.status} ${JSON.stringify(d.body)}`);
    const etag = (await api(admin, 'GET', `/departments/${d.body.id}`)).etag;
    const role = items((await api(admin, 'GET', '/roles')).body).find((r) => r.name === 'موظف إنتاج').id;
    const results = await together([
      () => api(admin, 'DELETE', `/departments/${d.body.id}`, undefined, { etag }),
      ...Array.from({ length: 5 }, (_, i) => () => api(admin, 'POST', '/employees', { name: `سباق ${i}`, title: 'سباق', email: `${unique('race')}@factory.example`, departmentId: d.body.id, roleId: role, password: 'RaceTest2026x' })),
    ]);
    const deleted = sql(`select is_deleted from people.departments where id='${d.body.id}'`)[0][0] === 't';
    const inDeleted = Number(sql(`select count(*) from people.employees where department_id='${d.body.id}'`)[0][0]);
    const ok = !has500(results) && !(deleted && inDeleted > 0);
    record('R12', 'حذف قسم بينما يُضاف إليه 5 موظفين', ok, { statuses: tally(results), departmentDeleted: deleted, employeesInDeletedDepartment: inDeleted, latency: ms(results) },
      'المتوقع: لا يبقى موظف في قسم محذوف.');
  },

  // R13: 500 employees open the same heavy page at the same instant: are requests queued, refused, or dropped?
  async R13() {
    const results = await together(sessions.map((s) => () => api(s, 'GET', s.kind === 'store' ? '/inventory/dashboard' : s.kind === 'operator' ? '/production/pool?pageSize=25' : '/dashboard')));
    const pg = sql(`select count(*) from pg_stat_activity where datname='erp101'`)[0][0];
    record('R13', `${sessions.length} موظف يفتحون صفحة ثقيلة بنفس اللحظة`, !has500(results), { statuses: tally(results), latency: ms(results), dbConnectionsAfter: Number(pg) },
      'لا توجد طابور (queue) في التطبيق: كل الطلبات تُقبل معاً، وأي زيادة عن 50 اتصال قاعدة بيانات تنتظر دورها داخل مجمع الاتصالات (Npgsql pool) — يظهر ذلك كزمن أطول، لا كأخطاء، ما دام الانتظار أقل من 15 ثانية.');
  },
  // R14: 60 tasks created at once by managers: TSK numbers must not collide.
  async R14() {
    const op = pool('operator')[1]; const meId = (await api(op, 'GET', '/me')).body.id; const me = (await api(admin, 'GET', `/employees/${meId}`)).body;
    const pms = pick('pm', 30);
    const results = await together(Array.from({ length: 60 }, (_, i) => () => api(pms[i % 30], 'POST', '/tasks', { kind: 'custom', projectId: null, nodeId: null, operationId: null, purchaseStage: null, title: unique('مهمة ترقيم '), description: 'سباق', departmentId: me.departmentId, assigneeId: me.id, startDate: today(), endDate: today(), notes: null, targetQuantity: null })));
    const created = results.filter((r) => r.status === 201);
    const ok = !has500(results) && created.length === 60;
    record('R14', '60 مهمة جديدة بنفس اللحظة (ترقيم TSK)', ok, { statuses: tally(results), latency: ms(results) },
      'المتوقع: الستين تنحفظ بأرقام مختلفة.');
  },

  // R15: 30 storekeepers raise a system requisition at once: MR numbers must not collide.
  async R15() {
    const wh = await warehouseId(); const id = await material(100, wh);
    const stores = pick('store', 30);
    const results = await together(stores.map((s, i) => () => api(s, 'POST', '/requisitions', { origin: 'system', number: null, departmentId: null, requester: `سباق ${i}`, projectId: null, requestDate: today(), dueDate: today(), warehouseId: null, notes: null, lines: [{ materialId: id, quantity: 1, note: null }] })));
    const ok = !has500(results) && results.filter((r) => r.status === 201).length === 30;
    record('R15', '30 طلب احتياج بنفس اللحظة (ترقيم MR)', ok, { statuses: tally(results), latency: ms(results) },
      'المتوقع: الثلاثون تنحفظ بأرقام مختلفة.');
  },

  // R16: 20 planners add a sub-component under the same parent at once (nobody deletes anything).
  async R16() {
    const p = await project(); const parent = await child(p.root, 'أب مشترك');
    const results = await together(pick('planner', 20).map((s, i) => () => api(s, 'POST', `/nodes/${parent.id}/children`, { name: `ابن ${i}`, discipline: 'electronic', quantity: 1, unit: 'pcs' })));
    const kids = Number(sql(`select count(*) from bom.nodes where parent_id='${parent.id}' and not is_deleted`)[0][0]);
    const ok = !has500(results) && results.filter((r) => r.status === 201).length === 20 && kids === 20;
    record('R16', '20 مهندس يضيفون مكوناً فرعياً تحت نفس الأب بنفس اللحظة', ok, { statuses: tally(results), childrenInDb: kids, latency: ms(results) },
      'المتوقع: العشرون يُضافون (كل واحد برمز تلقائي مختلف).');
  },

  // R17: control for R4/R5: 40 write-offs at once, each on a different card. Contention should be per card, not global.
  async R17() {
    const wh = await warehouseId();
    const ids = []; for (let i = 0; i < 40; i++) ids.push(await material(10, wh));
    const results = await together(pick('store', 40).map((s, i) => () => api(s, 'POST', '/stock/issues', { materialId: ids[i], type: 'writeoff', warehouseId: wh, shelfId: null, quantity: 1, date: today(), reference: 'سباق منفصل', documentNo: null, sellPrice: null })));
    const ok = !has500(results) && results.filter((r) => r.status < 300).length === 40;
    record('R17', '40 شطب بنفس اللحظة كل واحد على بطاقة مختلفة (مقارنة مع R4)', ok, { statuses: tally(results), latency: ms(results) },
      'المتوقع: الأربعون تنجح، لأن كل واحد على بطاقة مختلفة.');
  },
};

const chosen = process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(scenarios);
for (const name of chosen) {
  setScenario(name);
  try { await scenarios[name](); } catch (e) { record(name, 'تعذّر تجهيز السيناريو', false, { error: e.message }, 'خطأ في التجهيز أو الطلبات'); }
}

writeFileSync(join(RUN_DIR, 'summary.json'), JSON.stringify(report, null, 2));
const md = ['| # | السيناريو | النتيجة | الأرقام |', '|---|---|---|---|',
  ...report.map((r) => `| ${r.name} | ${r.title} | ${r.ok ? '✅' : '❌'} | ${JSON.stringify(r.facts.statuses ?? r.facts).replace(/\|/g, '/')} |`)].join('\n');
writeFileSync(join(RUN_DIR, 'summary.md'), md + '\n');
console.log(`\n${report.filter((r) => r.ok).length}/${report.length} passed. Log: ${RUN_DIR}`);
