import { http } from 'msw';
import { endpoints } from '../api/endpoints';
import { SUPER_ROLE } from '../constants/permissions';
import type {
  ChangePasswordRequest,
  LoginRequest,
  LoginResponse,
  RenameMeRequest,
} from '../types/api';
import { db } from './db';
import {
  api,
  denied,
  fail,
  ok,
  permissionsOf,
  readJson,
  refreshableRole,
  refreshTokenFor,
  tokenFor,
  wait,
  type MockRole,
} from './http';
import { supplierHandlers } from './suppliers';
import { userHandlers } from './users';

// The mock API: the same paths and shapes a real backend would serve (../types/api.ts). It also enforces
// what a real backend must: every request needs a valid session (401) and the right permission (403), so
// the UI is tested against an API that says no, not against one that always says yes.
//
// Demo users (any password):
//   anyone else  signs in as administrator
//   viewer       can read suppliers, every change answers 403
//   expired      signs in, then every request answers 401 (the "session ended" path)
//   blocked      the login itself answers 401 (the "wrong password" path)
//
// A resource's list, create, update and delete come from crudHandlers (crud.ts); see suppliers.ts.
// What stays here is what is not a plain list: the session and the signed-in user.

export const handlers = [
  http.post(api(endpoints.auth.login), async ({ request }) => {
    const body = await readJson<LoginRequest>(request);
    const username = typeof body.username === 'string' ? body.username.trim() : '';
    if (username === '' || typeof body.password !== 'string' || body.password === '') {
      return fail(request, 400, {
        ar: 'أدخل اسم المستخدم وكلمة المرور',
        en: 'Enter a user name and a password',
      });
    }
    const name = username.toLowerCase();
    if (name === 'blocked') {
      return fail(request, 401, {
        ar: 'اسم المستخدم أو كلمة المرور غير صحيحة',
        en: 'Wrong user name or password',
      });
    }
    const role: MockRole = name === 'viewer' ? 'viewer' : name === 'expired' ? 'expired' : 'admin';
    db.me = { ...db.me, username, displayName: username };
    const response: LoginResponse = {
      accessToken: tokenFor(role),
      refreshToken: refreshTokenFor(role),
      user: { id: `user-${role}`, username, name: username },
      roles: role === 'viewer' ? [] : [SUPER_ROLE],
      permissions: permissionsOf(role),
    };
    return ok(response);
  }),

  http.post(api(endpoints.auth.logout), async () => {
    await wait();
    return new Response(null, { status: 204 });
  }),

  http.post(api(endpoints.auth.refresh), async ({ request }) => {
    const { refreshToken } = await readJson<{ refreshToken: string }>(request);
    const role = typeof refreshToken === 'string' ? refreshableRole(refreshToken) : undefined;
    return role === undefined
      ? fail(request, 401, {
          ar: 'انتهت الجلسة، سجّل الدخول من جديد',
          en: 'Your session ended. Please sign in again.',
        })
      : ok({ accessToken: tokenFor(role), refreshToken: refreshTokenFor(role) });
  }),

  http.post(api(endpoints.auth.changePassword), async ({ request }) => {
    const refused = await denied(request);
    if (refused !== undefined) {
      return refused;
    }
    const body = await readJson<ChangePasswordRequest>(request);
    // The mock takes any password at sign-in; this one is always wrong here, so the message can be seen.
    if (body.currentPassword === 'wrong') {
      return fail(request, 400, {
        ar: 'كلمة المرور الحالية غير صحيحة',
        en: 'The current password is not right',
        field: 'currentPassword',
      });
    }
    await wait();
    return new Response(null, { status: 204 });
  }),

  http.get(api(endpoints.me), async ({ request }) => {
    const refused = await denied(request);
    return refused ?? ok(db.me);
  }),

  http.put(api(endpoints.me), async ({ request }) => {
    const refused = await denied(request);
    if (refused !== undefined) {
      return refused;
    }
    const body = await readJson<RenameMeRequest>(request);
    if (typeof body.displayName !== 'string' || body.displayName.trim() === '') {
      return fail(request, 400, {
        ar: 'الاسم مطلوب',
        en: 'The name is required',
        field: 'displayName',
      });
    }
    db.me = { ...db.me, displayName: body.displayName.trim() };
    return ok(db.me);
  }),

  ...supplierHandlers,
  ...userHandlers,
];
