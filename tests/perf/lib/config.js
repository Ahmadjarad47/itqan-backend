export const BASE_URL = __ENV.BASE_URL || 'http://localhost:8090';
export const API = `${BASE_URL}/api/v1`;
export const HUB_URL = `${BASE_URL.replace(/^http/, 'ws')}/hubs/live`;

// Demo accounts created by the seeder (Seed:Demo). Never send a wrong password: 5 failures lock the account.
const DEMO_PASSWORD = __ENV.DEMO_PASSWORD || 'Demo12345';
const user = (login) => ({ email: `${login}@factory.example`, password: DEMO_PASSWORD });

export const USERS = {
  admin: { email: __ENV.ADMIN_EMAIL || 'admin@factory.example', password: __ENV.ADMIN_PASSWORD || 'Admin12345' },
  pm: user('u-pm'),
  planner: user('u-eng'),
  buyer: user('u-buyer'),
  store: user('u-store'),
  operator: user('e-1'),
};

// Browsers ask for compressed responses; without this the tests measure far more network traffic than real users make.
// ACCEPT_ENCODING=identity turns it off. k6 decompresses the body itself.
export const ACCEPT_ENCODING = __ENV.ACCEPT_ENCODING || 'gzip';

export const TREND_STATS = ['avg', 'min', 'med', 'max', 'p(90)', 'p(95)', 'p(99)'];

const ENDPOINTS = [
  'GET /projects', 'GET /projects/{id}/tree', 'GET /materials', 'GET /purchases', 'GET /requisitions', 'GET /stock/movements',
  'GET /inventory/dashboard', 'GET /employees', 'GET /suppliers', 'GET /suppliers/{id}', 'GET /tasks/mine',
  'POST /suppliers', 'PUT /suppliers/{id}', 'DELETE /suppliers/{id}', 'POST /auth/login',
];

// Not real targets: naming a sub-metric in a threshold is what makes k6 print it, so the summary shows p95 per endpoint.
const PER_ENDPOINT = Object.fromEntries(ENDPOINTS.map((name) => [`http_req_duration{name:${name}}`, ['p(95)<600000']]));

// SLOs. Logins are tagged kind:auth and kept out of the latency targets (password hashing is slow on purpose).
export const THRESHOLDS = {
  ...PER_ENDPOINT,
  http_req_failed: ['rate<0.01'],
  checks: ['rate>0.99'],
  'http_req_duration{kind:read}': ['p(95)<500', 'p(99)<1500'],
  'http_req_duration{kind:write}': ['p(95)<800'],
};
