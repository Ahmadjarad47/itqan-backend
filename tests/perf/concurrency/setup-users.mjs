// Creates COUNT test employees perf-1..perf-N@factory.example (default 500) with a factory's role mix, and takes each one past the
// first sign-in password change, so the load test signs in as 500 different people. Safe to run again: existing ones are kept.
// Usage: ENV_FILE=../../../../erp101/.claude/test-8887.env node setup-users.mjs
import { ADMIN, PERF_PASSWORD, ENV, api, signIn, items, setScenario } from './lib.mjs';

const COUNT = Number(ENV.COUNT || 500);
const PARALLEL = Number(ENV.PARALLEL || 20);
const FIRST_PASSWORD = 'PerfFirst2026x';

// Out of 20 employees: 10 operators, 3 production managers, 2 planners, 3 buyers, 2 storekeepers (the load script uses the same mix).
const MIX = ['operator', 'operator', 'pm', 'operator', 'buyer', 'operator', 'planner', 'store', 'operator', 'pm',
  'operator', 'buyer', 'operator', 'store', 'operator', 'pm', 'planner', 'operator', 'buyer', 'operator'];
const ROLE_NAMES = { operator: 'موظف إنتاج', pm: 'مدير الإنتاج', planner: 'مهندس تخطيط', buyer: 'مسؤول المشتريات', store: 'أمين المستودع' };

setScenario('setup-users');
const admin = await signIn(ADMIN, 'admin');
const roles = items((await api(admin, 'GET', '/roles')).body);
const roleId = Object.fromEntries(Object.entries(ROLE_NAMES).map(([k, name]) => [k, roles.find((r) => r.name === name)?.id]));
const missing = Object.entries(roleId).filter(([, id]) => !id).map(([k]) => k);
if (missing.length) throw new Error(`roles not found: ${missing.join(', ')} (is the demo seed on?)`);
const departments = items((await api(admin, 'GET', '/departments')).body).map((d) => d.id);

const existing = new Set();
for (let page = 1; ; page++) {
  const res = await api(admin, 'GET', `/employees?q=perf-&page=${page}&pageSize=200`);
  const list = items(res.body);
  list.forEach((e) => existing.add(e.email));
  if (list.length < 200) break;
}
console.log(`existing perf employees: ${existing.size}`);

const results = { created: 0, kept: 0, failed: [] };
async function one(n) {
  const email = `perf-${n}@factory.example`;
  const kind = MIX[(n - 1) % MIX.length];
  if (!existing.has(email)) {
    const res = await api(admin, 'POST', '/employees', {
      name: `موظف اختبار ${n}`, title: `اختبار أداء — ${kind}`, email, departmentId: departments[n % departments.length], roleId: roleId[kind], password: FIRST_PASSWORD,
    });
    if (res.status !== 201) { results.failed.push(`${email}: create ${res.status} ${res.code ?? ''}`); return; }
    results.created++;
    // A new employee must pick a password at the first sign-in.
    const first = await signIn({ email, password: FIRST_PASSWORD }, email);
    if (first.mustChange) {
      const changed = await api(first, 'POST', '/me/password', { currentPassword: FIRST_PASSWORD, newPassword: PERF_PASSWORD });
      if (changed.status !== 200) results.failed.push(`${email}: change password ${changed.status} ${changed.code ?? ''}`);
    }
  } else {
    results.kept++;
  }
}

for (let start = 1; start <= COUNT; start += PARALLEL) {
  await Promise.all(Array.from({ length: Math.min(PARALLEL, COUNT - start + 1) }, (_, i) => one(start + i)));
  process.stdout.write(`\r${Math.min(start + PARALLEL - 1, COUNT)}/${COUNT}`);
}
console.log(`\ncreated ${results.created}, kept ${results.kept}, failed ${results.failed.length}`);
results.failed.slice(0, 10).forEach((f) => console.log('  ' + f));

// Every account must now sign in with the final password and not be asked to change it.
const probe = await signIn({ email: `perf-${COUNT}@factory.example`, password: PERF_PASSWORD }, `perf-${COUNT}`);
console.log(`probe perf-${COUNT}: signed in, mustChangePassword=${probe.mustChange}`);
