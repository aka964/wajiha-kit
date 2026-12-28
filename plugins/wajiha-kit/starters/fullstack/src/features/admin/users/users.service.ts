import { privateApi } from '../api/client';
import { endpoints } from '../api/endpoints';
import { ifMatch, withVersion, type Versioned } from '../api/versioned';
import type {
  CreateUserRequest,
  Page,
  UpdateUserRequest,
  User,
  UserListParams,
} from '../types/api';

export async function fetchUsers(params: UserListParams): Promise<Page<User>> {
  const { data } = await privateApi.get<Page<User>>(endpoints.users.list, {
    params: {
      q: params.q === undefined || params.q === '' ? undefined : params.q,
      role: params.role,
      isActive: params.isActive,
      page: params.page,
      pageSize: params.pageSize,
    },
  });
  return data;
}

/** With its version: a save sends it back, so nobody overwrites what someone else changed meanwhile. */
export async function fetchUser(id: string): Promise<Versioned<User>> {
  return withVersion(await privateApi.get<User>(endpoints.users.detail(encodeURIComponent(id))));
}

export async function createUser(payload: CreateUserRequest): Promise<User> {
  const { data } = await privateApi.post<User>(endpoints.users.create, payload, {
    successMessage: 'users.created',
    // The form shows the error (under the input it names, or a toast): see lib/apply-field-errors.ts.
    silentError: true,
  });
  return data;
}

export async function updateUser(
  id: string,
  payload: UpdateUserRequest,
  etag: string | null,
): Promise<User> {
  const { data } = await privateApi.put<User>(
    endpoints.users.update(encodeURIComponent(id)),
    payload,
    { successMessage: 'users.updated', silentError: true, ...ifMatch(etag) },
  );
  return data;
}

export async function resetUserPassword(id: string, newPassword: string): Promise<void> {
  await privateApi.post(
    endpoints.users.resetPassword(encodeURIComponent(id)),
    { newPassword },
    { successMessage: 'users.passwordReset', silentError: true },
  );
}
