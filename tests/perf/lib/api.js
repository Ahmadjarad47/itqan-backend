import http from 'k6/http';
import { check } from 'k6';
import { API, ACCEPT_ENCODING } from './config.js';

// `name` groups URLs that carry ids or query strings, so they do not create one metric series each.
function params(token, name, kind, headers = {}, responseType = 'text') {
  return {
    headers: Object.assign(
      { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json', 'Accept-Encoding': ACCEPT_ENCODING },
      headers,
    ),
    tags: { name, kind },
    responseType,
  };
}

function expectStatus(res, name, status) {
  check(res, { [`${name} -> ${status}`]: (r) => r.status === status });
  return res;
}

/** A read whose body is thrown away (saves k6 memory at high VU counts). */
export function read(token, path, name) {
  return expectStatus(http.get(`${API}/${path}`, params(token, name, 'read', {}, 'none')), name, 200);
}

export function readJson(token, path, name) {
  return expectStatus(http.get(`${API}/${path}`, params(token, name, 'read')), name, 200);
}

export function create(token, path, body, name) {
  return expectStatus(http.post(`${API}/${path}`, JSON.stringify(body), params(token, name, 'write')), name, 201);
}

export function update(token, path, body, etag, name) {
  return expectStatus(http.put(`${API}/${path}`, JSON.stringify(body), params(token, name, 'write', { 'If-Match': etag })), name, 200);
}

export function remove(token, path, etag, name) {
  const res = http.del(`${API}/${path}`, null, params(token, name, 'write', { 'If-Match': etag }));
  check(res, { [`${name} -> 2xx`]: (r) => r.status >= 200 && r.status < 300 });
  return res;
}
