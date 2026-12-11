// Samples the server while a test runs, every INTERVAL_S seconds (default 2), into <run dir>/monitor.jsonl:
// container CPU and memory, database connections by state and wait event, and locks that are waiting.
// Stops after DURATION_S seconds, or when the file STOP_FILE appears. At the end copies the container's log since the start to server.log.
// Usage: RUN_DIR=<dir> node monitor.mjs
import { appendFileSync, existsSync, writeFileSync } from 'node:fs';
import { execFileSync, spawnSync } from 'node:child_process';
import { join } from 'node:path';

const CONTAINER = process.env.CONTAINER || 'erp101';
const DIR = process.env.RUN_DIR;
if (!DIR) throw new Error('RUN_DIR is required');
const INTERVAL = Number(process.env.INTERVAL_S || 2) * 1000;
const DURATION = Number(process.env.DURATION_S || 3600) * 1000;
const STOP = process.env.STOP_FILE || join(DIR, 'STOP');
const since = new Date().toISOString();

const run = (args) => { try { return execFileSync('docker', args, { encoding: 'utf8', timeout: 10000 }); } catch (e) { return `ERR ${e.message}`; } };
const sql = (q) => run(['exec', '-u', 'postgres', CONTAINER, 'psql', '-d', 'erp101', '-tAF', '\t', '-c', q]).trim();

function sample() {
  const stats = run(['stats', '--no-stream', '--format', '{{.CPUPerc}}\t{{.MemUsage}}\t{{.PIDs}}', CONTAINER]).trim().split('\t');
  const states = Object.fromEntries(sql(`select coalesce(state,'?') || '/' || coalesce(wait_event_type,'-') || ':' || coalesce(wait_event,'-'), count(*)
      from pg_stat_activity where datname='erp101' and pid <> pg_backend_pid() group by 1`).split('\n').filter(Boolean).map((l) => l.split('\t')).map(([k, v]) => [k, Number(v)]));
  const waitingLocks = Number(sql(`select count(*) from pg_locks where not granted`) || 0);
  const longest = sql(`select coalesce(max(extract(epoch from now() - query_start))::numeric(10,2), 0) from pg_stat_activity where datname='erp101' and state='active' and pid <> pg_backend_pid()`);
  const dbConns = Object.values(states).reduce((a, b) => a + b, 0);
  appendFileSync(join(DIR, 'monitor.jsonl'), JSON.stringify({ t: new Date().toISOString(), cpu: stats[0], mem: stats[1], pids: Number(stats[2]), dbConns, states, waitingLocks, longestActiveSeconds: Number(longest) }) + '\n');
}

const end = Date.now() + DURATION;
while (Date.now() < end && !existsSync(STOP)) {
  const t = Date.now();
  sample();
  await new Promise((r) => setTimeout(r, Math.max(0, INTERVAL - (Date.now() - t))));
}
// The API logs to stdout and PostgreSQL to stderr: keep both, in time order (each line carries its timestamp).
const logs = spawnSync('docker', ['logs', '--since', since, '--timestamps', CONTAINER], { encoding: 'utf8', maxBuffer: 1024 * 1024 * 512 });
writeFileSync(join(DIR, 'server.log'), (logs.stdout + logs.stderr).split('\n').filter(Boolean).sort().join('\n') + '\n');
console.log(`monitor stopped; server log saved (${DIR})`);
