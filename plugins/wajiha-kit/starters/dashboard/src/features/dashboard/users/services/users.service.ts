import { privateApi } from '@/api/client/private/private';
import { ifMatch, withVersion, type Versioned } from '@/api/versioned';
import { endpoints } from '@/constants/api';
import type { ResetPasswordRequest } from '@/types/api/users';
import { toBackendSort } from '@/utils/table-state';
import type {
  NewUserPayload,
  UserListParams,
  UserListResponse,
  UserPayload,
  UserRow,
} from '../types/types';

interface RequestOptions {
  signal?: AbortSignal;
}

/** UI params -> the backend's names: `page`, `pageSize`, `sort=name,asc`. */
export function toUserListQuery(
  params: UserListParams,
): Record<string, string | number | boolean> {
  const query: Record<string, string | number | boolean> = {
    page: params.page,
    pageSize: params.pageSize,
  };
  const sort = toBackendSort(params.sort);
  if (sort) {
    query.sort = sort;
  }
  if (params.q) {
    query.q = params.q;
  }
  if (params.role !== 'all') {
    query.role = params.role;
  }
  if (params.status !== 'all') {
    query.isActive = params.status === 'active';
  }
  return query;
}

export async function fetchUsers(
  params: UserListParams,
  options?: RequestOptions,
): Promise<UserListResponse> {
  const { data } = await privateApi.get<UserListResponse>(
    endpoints.users.list,
    { params: toUserListQuery(params), signal: options?.signal },
  );
  return data;
}

/** With its version: a save sends it back, so nobody overwrites what someone else changed meanwhile. */
export async function fetchUser(
  id: string,
  options?: RequestOptions,
): Promise<Versioned<UserRow>> {
  return withVersion(
    await privateApi.get<UserRow>(endpoints.users.detail(id), {
      signal: options?.signal,
    }),
  );
}

export async function createUser(payload: NewUserPayload): Promise<UserRow> {
  const { data } = await privateApi.post<UserRow>(
    endpoints.users.create,
    payload,
    { successMessage: 'users.messages.created' },
  );
  return data;
}

export async function updateUser(
  id: string,
  payload: UserPayload,
  etag: string | null,
): Promise<UserRow> {
  const { data } = await privateApi.put<UserRow>(
    endpoints.users.update(id),
    payload,
    { successMessage: 'users.messages.updated', ...ifMatch(etag) },
  );
  return data;
}

export async function resetUserPassword(
  id: string,
  payload: ResetPasswordRequest,
): Promise<void> {
  await privateApi.post(endpoints.users.resetPassword(id), payload, {
    successMessage: 'users.messages.passwordReset',
  });
}
