import http from 'k6/http';
import { check, fail } from 'k6';
import { API, ACCEPT_ENCODING } from './config.js';

// The access token lives 15 minutes; log in again a bit earlier. The refresh cookie is Secure, so it is not used over http.
const MAX_TOKEN_AGE_MS = Number(__ENV.TOKEN_MAX_AGE_S || 780) * 1000;

// One cache per VU (each VU has its own copy of module scope).
const cache = {};

export function login(user) {
  const res = http.post(`${API}/auth/login`, JSON.stringify({ email: user.email, password: user.password }), {
    headers: { 'Content-Type': 'application/json', 'Accept-Encoding': ACCEPT_ENCODING },
    tags: { name: 'POST /auth/login', kind: 'auth' },
  });
  if (!check(res, { 'login 200': (r) => r.status === 200 })) {
    return null;
  }
  return res.json('accessToken');
}

export function mustLogin(user) {
  const token = login(user);
  if (!token) {
    fail(`login failed for ${user.email}. Is the stack seeded and APP_AUTH_PER_MINUTE raised?`);
  }
  return token;
}

export function tokenFor(user) {
  const entry = cache[user.email];
  if (entry && Date.now() - entry.at < MAX_TOKEN_AGE_MS) {
    return entry.token;
  }
  const token = login(user);
  if (token) {
    cache[user.email] = { token, at: Date.now() };
  }
  return token;
}
