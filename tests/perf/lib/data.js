import http from 'k6/http';
import exec from 'k6/execution';
import { fail } from 'k6';
import { API, BASE_URL, USERS } from './config.js';
import { mustLogin } from './auth.js';
import { readJson, remove } from './api.js';

export const PREFIX = 'PERF-';

export function supplierBody(name) {
  return {
    name,
    category: 'perf',
    rating: 3,
    contactPerson: 'k6',
    phone: '000',
    email: 'perf@example.com',
    city: 'perf',
  };
}

export function uniqueName() {
  return `${PREFIX}${exec.vu.idInTest}-${Date.now()}-${Math.floor(Math.random() * 1e6)}`;
}

/** setup(): fail fast if the stack is down, and collect the ids the journeys read. */
export function prepare() {
  const health = http.get(`${BASE_URL}/health`, { tags: { name: 'GET /health', kind: 'setup' } });
  if (health.status !== 200) {
    fail(`${BASE_URL}/health returned ${health.status}. Start the stack first (see README).`);
  }
  const token = mustLogin(USERS.admin);
  const res = http.get(`${API}/projects?pageSize=200`, {
    headers: { Authorization: `Bearer ${token}` },
    tags: { name: 'setup projects', kind: 'setup' },
  });
  const body = res.status === 200 ? res.json() : null;
  const projectIds = ((body && body.items) || []).map((p) => p.id);
  if (projectIds.length === 0) {
    fail(`no projects found (status ${res.status}). The stack must run with SEED_DEMO=true.`);
  }
  return { projectIds, token };
}

/** teardown(): delete the suppliers the run left behind. */
export function cleanup() {
  const token = mustLogin(USERS.admin);
  const res = readJson(token, `suppliers?q=${PREFIX}`, 'teardown list suppliers');
  if (res.status !== 200) {
    return;
  }
  const body = res.json();
  const items = Array.isArray(body) ? body : body.items || [];
  items
    .filter((s) => s.name.startsWith(PREFIX))
    .forEach((s) => {
      // The list carries no version: If-Match comes from the ETag of the single record.
      const one = readJson(token, `suppliers/${s.id}`, 'teardown get supplier');
      if (one.status === 200) {
        remove(token, `suppliers/${s.id}`, one.headers.Etag, 'teardown delete supplier');
      }
    });
}
