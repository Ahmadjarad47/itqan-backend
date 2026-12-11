// Shared helpers for the concurrency tests: settings, sign-in, and one JSON line per request in the run's log.
// Never point these tests at production: they write, delete and hammer the service.
import { appendFileSync, mkdirSync, readFileSync, existsSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));

/** KEY=VALUE lines of the stack's env file (ENV_FILE), then the process environment on top. */
function settings() {
  const file = process.env.ENV_FILE;
  const fromFile = file && existsSync(file)
    ? Object.fromEntries(readFileSync(file, 'utf8').split(/\r?\n/).filter((l) => l && !l.startsWith('#') && l.includes('='))
      .map((l) => [l.slice(0, l.indexOf('=')).trim(), l.slice(l.indexOf('=') + 1).trim()]))
    : {};
  return { ...fromFile, ...process.env };
}

export const ENV = settings();
export const BASE_URL = ENV.BASE_URL || `http://localhost:${ENV.APP_HTTP_PORT || 8090}`;
export const API = `${BASE_URL}/api/v1`;
export const CONTAINER = ENV.CONTAINER || 'erp101';
export const ADMIN = { email: ENV.APP_ADMIN_EMAIL || 'admin@factory.example', password: ENV.APP_ADMIN_PASSWORD || 'Admin12345' };
export const DEMO_PASSWORD = ENV.APP_DEMO_PASSWORD || 'Demo12345';
/** The password every generated test employee ends with (they must change the one they were created with). */
export const PERF_PASSWORD = ENV.PERF_PASSWORD || 'PerfUser2026x';

// ── the run's log ───────────────────────────────────────────────────────
export const RUN_ID = ENV.RUN_ID || `${new Date().toISOString().replace(/[-:]/g, '').slice(0, 15)}`;
export const RUN_DIR = join(here, '..', 'results', `${ENV.RUN_NAME || 'run'}-${RUN_ID}`);
mkdirSync(RUN_DIR, { recursive: true });
const LOG = join(RUN_DIR, 'requests.jsonl');
let scenario = 'setup';
export const setScenario = (name) => { scenario = name; };

/** Every request: when, which scenario and user, what, the answer (status, problem code, ETag) and how long it took. */
function log(entry) {
  appendFileSync(LOG, JSON.stringify({ t: new Date().toISOString(), scenario, ...entry }) + '\n');
}

/**
 * One API call. Never throws on an HTTP error: returns { status, body, etag, ms, code }. A network failure becomes status 0
 * with the error message, so a scenario can count it like any other outcome.
 */
export async function api(session, method, path, body, { etag, raw, headers: extra } = {}) {
  const headers = { ...(extra ?? {}) };
  if (session?.token) headers.Authorization = `Bearer ${session.token}`;
  if (etag) headers['If-Match'] = etag;
  let payload;
  if (body !== undefined) { headers['Content-Type'] = 'application/json'; payload = JSON.stringify(body); }
  const started = performance.now();
  let status = 0; let text = ''; let tag = null; let error = null;
  try {
    const res = await fetch(API + path, { method, headers, body: payload });
    status = res.status;
    tag = res.headers.get('etag');
    text = raw ? '' : await res.text();
  } catch (e) {
    error = String(e.cause?.code || e.message);
  }
  const ms = Math.round(performance.now() - started);
  let json = null;
  try { json = text ? JSON.parse(text) : null; } catch { json = text; }
  const code = json && typeof json === 'object' ? json.code ?? null : null;
  log({ user: session?.label ?? '-', method, path: path.replace(/[0-9a-f]{8}-[0-9a-f-]{27}/g, '{id}'), id: path.match(/[0-9a-f]{8}-[0-9a-f-]{27}/)?.[0],
    status, ms, code, detail: status >= 400 && json && typeof json === 'object' ? (json.detail ?? json.title ?? null) : null, error });
  return { status, body: json, etag: tag, ms, code, error };
}

export async function signIn(user, label = user.email) {
  const res = await api({ label }, 'POST', '/auth/login', { email: user.email, password: user.password });
  if (res.status !== 200) throw new Error(`sign-in ${user.email}: ${res.status} ${JSON.stringify(res.body)}`);
  return { token: res.body.accessToken, label, mustChange: !!res.body.mustChangePassword };
}

export const items = (b) => (Array.isArray(b) ? b : b?.items ?? b?.page?.items ?? []);
export const today = () => new Date().toISOString().slice(0, 10);
export const unique = (prefix) => `${prefix}${Date.now().toString(36).toUpperCase()}${Math.floor(Math.random() * 1e4)}`;

/** A SQL query in the stack's PostgreSQL (the all-in-one container), for checks the API cannot see. Returns rows of text columns. */
export function sql(query) {
  const out = execFileSync('docker', ['exec', '-u', 'postgres', CONTAINER, 'psql', '-d', 'erp101', '-tAF', '\t', '-c', query], { encoding: 'utf8' });
  return out.split('\n').filter(Boolean).map((l) => l.split('\t'));
}

/** Counts of statuses (and problem codes) in a list of results, e.g. { "200": 1, "412 Request.Stale": 49 }. */
export function tally(results) {
  const counts = {};
  for (const r of results) {
    const key = r.code && r.status >= 400 ? `${r.status} ${r.code}` : String(r.status);
    counts[key] = (counts[key] ?? 0) + 1;
  }
  return counts;
}

/** Fires every call at once (as close to the same instant as one process can) and waits for all of them. */
export const together = (calls) => Promise.all(calls.map((call) => call()));
