// Reads a k6 CSV output (requests.csv.gz) and writes analysis.md next to it: per endpoint the count, the status codes, and
// p50/p95/p99 latency; the problem codes behind the conflicts; and a 30-second timeline of load, latency and server errors.
// Usage: node analyze-k6.mjs <run dir>
import { createReadStream, writeFileSync, existsSync, readFileSync } from 'node:fs';
import { createGunzip } from 'node:zlib';
import { createInterface } from 'node:readline';
import { join } from 'node:path';

const dir = process.argv[2];
const file = join(dir, 'requests.csv.gz');
const rl = createInterface({ input: createReadStream(file).pipe(createGunzip()) });

let header = null;
const byName = new Map();
const timeline = new Map();
const conflictCodes = new Map();
const pct = (s, p) => s.length ? s[Math.min(s.length - 1, Math.floor(s.length * p))] : 0;

for await (const line of rl) {
  const cols = line.split(',');
  if (!header) { header = Object.fromEntries(cols.map((c, i) => [c, i])); continue; }
  const metric = cols[header.metric_name];
  const name = cols[header.name] || '';
  const t = Number(cols[header.timestamp]);
  if (metric === 'conflicts') {
    const extra = new URLSearchParams(cols[header.extra_tags] ?? '');
    const key = `${name} ${cols[header.status] || extra.get('status') || ''} ${extra.get('code') || ''}`.trim();
    conflictCodes.set(key, (conflictCodes.get(key) ?? 0) + Number(cols[header.metric_value]));
    continue;
  }
  if (metric !== 'http_req_duration' || name.startsWith('setup')) continue;
  const value = Number(cols[header.metric_value]);
  const status = cols[header.status];
  const e = byName.get(name) ?? { durations: [], statuses: {} };
  e.durations.push(value);
  e.statuses[status] = (e.statuses[status] ?? 0) + 1;
  byName.set(name, e);
  const slot = Math.floor(t / 30) * 30;
  const s = timeline.get(slot) ?? { n: 0, d: [], err: 0 };
  s.n++; s.d.push(value); if (status === '0' || status >= '500') s.err++;
  timeline.set(slot, s);
}

const lines = ['## لكل رابط', '', '| الرابط | العدد | الحالات | p50 | p95 | p99 | الأقصى |', '|---|---|---|---|---|---|---|'];
const rows = [...byName.entries()].sort((a, b) => b[1].durations.length - a[1].durations.length);
for (const [name, e] of rows) {
  const s = e.durations.sort((a, b) => a - b);
  const statuses = Object.entries(e.statuses).sort().map(([k, v]) => `${k}×${v}`).join(' ');
  lines.push(`| ${name} | ${s.length} | ${statuses} | ${pct(s, 0.5).toFixed(0)} | ${pct(s, 0.95).toFixed(0)} | ${pct(s, 0.99).toFixed(0)} | ${s[s.length - 1].toFixed(0)} |`);
}
lines.push('', '## التعارضات (409/412/422) حسب الرابط والرمز', '', '| الرابط الحالة الرمز | العدد |', '|---|---|');
[...conflictCodes.entries()].sort((a, b) => b[1] - a[1]).forEach(([k, v]) => lines.push(`| ${k} | ${v} |`));

lines.push('', '## الخط الزمني (كل 30 ثانية)', '', '| الوقت | طلبات/ث | p50 | p95 | أخطاء خادم |', '|---|---|---|---|---|');
const start = Math.min(...timeline.keys());
for (const [slot, s] of [...timeline.entries()].sort((a, b) => a[0] - b[0])) {
  const d = s.d.sort((a, b) => a - b);
  lines.push(`| +${Math.round((slot - start) / 60 * 10) / 10}د | ${(s.n / 30).toFixed(0)} | ${pct(d, 0.5).toFixed(0)} | ${pct(d, 0.95).toFixed(0)} | ${s.err} |`);
}

// The server side, from monitor.jsonl: peaks of CPU, database connections and lock waits.
const mon = join(dir, 'monitor.jsonl');
if (existsSync(mon)) {
  const m = readFileSync(mon, 'utf8').trim().split('\n').map((l) => JSON.parse(l));
  const peak = (f) => Math.max(...m.map(f));
  const waits = {};
  m.forEach((x) => Object.entries(x.states).forEach(([k, v]) => { waits[k] = Math.max(waits[k] ?? 0, v); }));
  lines.push('', '## الخادم (عينات monitor.jsonl)', '',
    `- العينات: ${m.length}، أعلى استهلاك معالج: ${peak((x) => parseFloat(x.cpu)).toFixed(0)}% (من ${16 * 100}% لـ16 نواة)`,
    `- أعلى ذاكرة: ${m.map((x) => x.mem).sort((a, b) => parseFloat(b) - parseFloat(a))[0]}`,
    `- أعلى عدد اتصالات قاعدة بيانات: ${peak((x) => x.dbConns)} (حد المجمّع 50)، أعلى أقفال منتظرة: ${peak((x) => x.waitingLocks)}، أطول استعلام نشط: ${peak((x) => x.longestActiveSeconds)} ث`,
    `- حالات الاتصالات (الأعلى لكل حالة): ${Object.entries(waits).map(([k, v]) => `${k}=${v}`).join('، ')}`);
}

writeFileSync(join(dir, 'analysis.md'), lines.join('\n') + '\n');
console.log(lines.join('\n'));
