import { http } from 'msw';
import { endpoints } from '@/constants/api';
import type {
  CreateUserRequest,
  ResetPasswordRequest,
  UserResponse,
  UpdateUserRequest,
} from '@/types/api/users';
import {
  api,
  boolParam,
  fail,
  intParam,
  isStale,
  matches,
  noContent,
  notFound,
  nowIso,
  ok,
  paginate,
  param,
  readJson,
  sameCode,
  sortBy,
  staleVersion,
  textParam,
  validationProblem,
  versioned,
} from '../core';
import { newId } from '../seed/base';
import { ME_USER_ID } from '../seed/people';
import { users } from '../seed/users';

const PASSWORD_MIN = 10;

const SORTABLE = {
  username: (row: UserResponse) => row.username,
  name: (row: UserResponse) => row.name,
  createdAt: (row: UserResponse) => row.createdAt,
};

interface FieldProblem {
  field: string;
  ar: string;
  en: string;
}

/** The record's version: its content, so any change gives a new one. */
const versionOf = (row: UserResponse) =>
  encodeURIComponent(JSON.stringify(row));

/** A malformed body (readJson returns {}) must fail validation, not throw. */
function text(value: unknown): string {
  return typeof value === 'string' ? value.trim() : '';
}

const findPerson = (id: string) => users.find((row) => row.id === id);

function required(field: string): FieldProblem {
  return { field, ar: 'هذا الحقل مطلوب', en: 'This field is required' };
}

function passwordProblems(field: string, password: unknown): FieldProblem[] {
  return typeof password === 'string' && password.length >= PASSWORD_MIN
    ? []
    : [
        {
          field,
          ar: 'كلمة المرور قصيرة',
          en: 'The password is too short',
        },
      ];
}

function accessProblems(
  body: Pick<UpdateUserRequest, 'name' | 'role'>,
): FieldProblem[] {
  const problems: FieldProblem[] = [];
  if (!text(body.name)) {
    problems.push(required('name'));
  }
  if (!text(body.role)) {
    problems.push(required('role'));
  }
  return problems;
}

function toAccess(body: Pick<UpdateUserRequest, 'name' | 'role'>) {
  return { name: text(body.name), role: body.role };
}

export const userHandlers = [
  http.get(api(endpoints.users.list), async ({ request }) => {
    const url = new URL(request.url);
    const q = textParam(url, 'q');
    const role = textParam(url, 'role');
    const isActive = boolParam(url, 'isActive');
    const rows = users.filter(
      (person) =>
        matches(q, person.username, person.name) &&
        (role === '' || person.role === role) &&
        (isActive === undefined || person.isActive === isActive),
    );
    return ok(
      paginate(
        sortBy(rows, url, SORTABLE),
        intParam(url, 'page', 1),
        intParam(url, 'pageSize', 10),
      ),
    );
  }),

  http.post(api(endpoints.users.create), async ({ request }) => {
    const body = await readJson<CreateUserRequest>(request);
    const problems = [
      ...(text(body.username) ? [] : [required('username')]),
      ...passwordProblems('password', body.password),
      ...accessProblems(body),
    ];
    if (users.some((row) => sameCode(row.username, body.username))) {
      problems.push({
        field: 'username',
        ar: 'اسم المستخدم مستخدم مسبقاً',
        en: 'This username is already in use',
      });
    }
    if (problems.length > 0) {
      return validationProblem(request, problems);
    }
    const person: UserResponse = {
      id: newId(),
      username: text(body.username),
      ...toAccess(body),
      isActive: true,
      createdAt: nowIso(),
    };
    users.unshift(person);
    return ok({ ...person }, 201);
  }),

  http.get(api(endpoints.users.detail(':id')), async ({ params, request }) => {
    const person = findPerson(param(params, 'id'));
    return person
      ? versioned({ ...person }, versionOf(person))
      : notFound(request);
  }),

  http.put(api(endpoints.users.update(':id')), async ({ params, request }) => {
    const person = findPerson(param(params, 'id'));
    if (!person) {
      return notFound(request);
    }
    if (isStale(request, versionOf(person))) {
      return staleVersion(request);
    }
    const body = await readJson<UpdateUserRequest>(request);
    const problems = accessProblems(body);
    if (problems.length > 0) {
      return validationProblem(request, problems);
    }
    const next = { ...toAccess(body), isActive: body.isActive === true };
    if (
      person.id === ME_USER_ID &&
      (next.role !== person.role || next.isActive !== person.isActive)
    ) {
      return fail(
        request,
        409,
        'لا يمكنك تغيير صلاحياتك بنفسك',
        'You cannot change your own access',
      );
    }
    Object.assign(person, next);
    return versioned({ ...person }, versionOf(person));
  }),

  http.post(
    api(endpoints.users.resetPassword(':id')),
    async ({ params, request }) => {
      const id = param(params, 'id');
      if (!findPerson(id)) {
        return notFound(request);
      }
      if (id === ME_USER_ID) {
        return fail(
          request,
          409,
          'غيّر كلمة مرورك من قائمة الحساب',
          'Change your own password from the account menu',
        );
      }
      const body = await readJson<ResetPasswordRequest>(request);
      const problems = passwordProblems('newPassword', body.newPassword);
      return problems.length > 0
        ? validationProblem(request, problems)
        : noContent();
    },
  ),
];
