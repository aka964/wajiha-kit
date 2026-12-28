import { http, HttpResponse } from 'msw';
import { endpoints } from '../api/endpoints';
import { PERMS } from '../constants/permissions';
import type { CreateUserRequest, Page, UpdateUserRequest, User } from '../types/api';
import { db } from './db';
import {
  api,
  denied,
  fail,
  isText,
  normalize,
  ok,
  readJson,
  stale,
  versioned,
  wait,
  type FieldMessage,
} from './http';
import { ME_ID } from './seed';

const PASSWORD_MIN = 10;

const NOT_FOUND: FieldMessage = { ar: 'المستخدم غير موجود', en: 'User not found' };
const SHORT = { ar: 'كلمة المرور قصيرة', en: 'The password is too short' };

const isLongEnough = (value: unknown): boolean =>
  typeof value === 'string' && value.length >= PASSWORD_MIN;

/** Users are stopped, never deleted, and nobody changes their own access: not a plain CRUD resource. */
export const userHandlers = [
  http.get(api(endpoints.users.list), async ({ request }) => {
    const refused = await denied(request, PERMS.user.read);
    if (refused !== undefined) {
      return refused;
    }
    const { searchParams } = new URL(request.url);
    const query = normalize(searchParams.get('q') ?? '');
    const role = searchParams.get('role');
    const isActive = searchParams.get('isActive');
    const rows = db.users.filter(
      (row) =>
        (query === '' ||
          normalize(row.username).includes(query) ||
          normalize(row.name).includes(query)) &&
        (role === null || row.role === role) &&
        (isActive === null || String(row.isActive) === isActive),
    );
    const page = Math.max(1, Number(searchParams.get('page') ?? 1));
    const pageSize = Number(searchParams.get('pageSize') ?? 10);
    const response: Page<User> = {
      items: rows.slice((page - 1) * pageSize, page * pageSize),
      total: rows.length,
      page,
      pageSize,
    };
    return ok(response);
  }),

  http.post(api(endpoints.users.create), async ({ request }) => {
    const refused = await denied(request, PERMS.user.create);
    if (refused !== undefined) {
      return refused;
    }
    const body = await readJson<CreateUserRequest>(request);
    if (!isText(body.username) || !isText(body.name) || !isText(body.role)) {
      return fail(request, 400, {
        ar: 'الاسم واسم المستخدم والدور مطلوبة',
        en: 'The name, the user name and the role are required',
      });
    }
    if (!isLongEnough(body.password)) {
      return fail(request, 400, { ...SHORT, field: 'password' });
    }
    const { username } = body;
    if (db.users.some((row) => normalize(row.username) === normalize(username))) {
      return fail(request, 409, {
        ar: 'اسم المستخدم مستخدم مسبقاً',
        en: 'This user name is already used',
        field: 'username',
      });
    }
    db.nextId += 1;
    const row: User = {
      id: `user-${db.nextId}`,
      username: username.trim(),
      name: body.name.trim(),
      role: body.role,
      isActive: true,
      createdAt: new Date().toISOString(),
    };
    db.users.unshift(row);
    return ok(row, 201);
  }),

  http.get(api(endpoints.users.detail(':id')), async ({ params, request }) => {
    const refused = await denied(request, PERMS.user.read);
    if (refused !== undefined) {
      return refused;
    }
    const row = db.users.find((item) => item.id === params['id']);
    return row === undefined ? fail(request, 404, NOT_FOUND) : versioned(row);
  }),

  http.put(api(endpoints.users.update(':id')), async ({ params, request }) => {
    const refused = await denied(request, PERMS.user.update);
    if (refused !== undefined) {
      return refused;
    }
    const row = db.users.find((item) => item.id === params['id']);
    if (row === undefined) {
      return fail(request, 404, NOT_FOUND);
    }
    const outdated = stale(request, row);
    if (outdated !== undefined) {
      return outdated;
    }
    const body = await readJson<UpdateUserRequest>(request);
    if (!isText(body.name) || !isText(body.role) || typeof body.isActive !== 'boolean') {
      return fail(request, 400, {
        ar: 'الاسم والدور مطلوبان',
        en: 'The name and the role are required',
      });
    }
    if (row.id === ME_ID && (body.role !== row.role || body.isActive !== row.isActive)) {
      return fail(request, 409, {
        ar: 'لا يمكنك تغيير دورك أو حالتك',
        en: 'You cannot change your own role or state',
      });
    }
    Object.assign(row, { name: body.name.trim(), role: body.role, isActive: body.isActive });
    return versioned(row);
  }),

  http.post(api(endpoints.users.resetPassword(':id')), async ({ params, request }) => {
    const refused = await denied(request, PERMS.user.update);
    if (refused !== undefined) {
      return refused;
    }
    if (!db.users.some((item) => item.id === params['id'])) {
      return fail(request, 404, NOT_FOUND);
    }
    const body = await readJson<{ newPassword: string }>(request);
    if (!isLongEnough(body.newPassword)) {
      return fail(request, 400, { ...SHORT, field: 'newPassword' });
    }
    await wait();
    return new HttpResponse(null, { status: 204 });
  }),
];
