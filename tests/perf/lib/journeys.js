import exec from 'k6/execution';
import { sleep } from 'k6';
import { USERS } from './config.js';
import { tokenFor } from './auth.js';
import { read, readJson, create, update, remove } from './api.js';
import { supplierBody, uniqueName } from './data.js';

const THINK = Number(__ENV.THINK_S || 1);
const think = () => sleep(THINK * (0.5 + Math.random()));
const pick = (list) => list[Math.floor(Math.random() * list.length)];

function planningRead(token, data) {
  read(token, 'projects?page=1&pageSize=50', 'GET /projects');
  think();
  read(token, `projects/${pick(data.projectIds)}/tree`, 'GET /projects/{id}/tree');
  think();
  read(token, 'materials?page=1&pageSize=50', 'GET /materials');
  think();
  read(token, 'purchases?page=1&pageSize=50', 'GET /purchases');
  think();
  read(token, 'employees?page=1&pageSize=50', 'GET /employees');
}

function stockRead(token) {
  read(token, 'inventory/dashboard', 'GET /inventory/dashboard');
  think();
  read(token, 'materials?page=1&pageSize=50', 'GET /materials');
  think();
  read(token, 'requisitions?page=1&pageSize=50', 'GET /requisitions');
  think();
  read(token, 'stock/movements?page=1&pageSize=50', 'GET /stock/movements');
}

function operatorRead(token) {
  read(token, 'tasks/mine', 'GET /tasks/mine');
  think();
  read(token, 'employees?page=1&pageSize=50', 'GET /employees');
}

// One supplier per VU: the previous one is deleted before a new one is made, so the data does not keep growing.
const own = { id: null };

function deleteOwn(token) {
  if (!own.id) return;
  const res = readJson(token, `suppliers/${own.id}`, 'GET /suppliers/{id}');
  if (res.status === 200) {
    remove(token, `suppliers/${own.id}`, res.headers.Etag, 'DELETE /suppliers/{id}');
  }
  own.id = null;
}

function createOwn(token) {
  deleteOwn(token);
  think();
  const res = create(token, 'suppliers', supplierBody(uniqueName()), 'POST /suppliers');
  if (res.status === 201) own.id = res.json('id');
}

function updateOwn(token) {
  if (!own.id) createOwn(token);
  if (!own.id) return;
  const res = readJson(token, `suppliers/${own.id}`, 'GET /suppliers/{id}');
  if (res.status !== 200) return;
  think();
  const body = supplierBody(res.json('name'));
  body.rating = 1 + Math.floor(Math.random() * 5);
  update(token, `suppliers/${own.id}`, body, res.headers.Etag, 'PUT /suppliers/{id}');
}

function buyerWork(token) {
  read(token, 'suppliers', 'GET /suppliers');
  think();
  // 2 creates for every update.
  if (Math.random() < 2 / 3) createOwn(token);
  else updateOwn(token);
}

// 20 slots: 70% of the VUs only read; 30% are buyers, who create (about 20%) and update (about 10%).
const slots = (count, user, run) => Array.from({ length: count }, () => ({ user, run }));
const MIX = [
  ...slots(1, USERS.buyer, buyerWork), // first, so even a 1-VU run exercises writes
  ...slots(4, USERS.pm, planningRead),
  ...slots(4, USERS.planner, planningRead),
  ...slots(2, USERS.admin, planningRead),
  ...slots(2, USERS.store, stockRead),
  ...slots(2, USERS.operator, operatorRead),
  ...slots(5, USERS.buyer, buyerWork),
];

export function userJourney(data) {
  const slot = MIX[(exec.vu.idInTest - 1) % MIX.length];
  const token = tokenFor(slot.user);
  if (!token) {
    sleep(5);
    return;
  }
  slot.run(token, data);
  think();
}
