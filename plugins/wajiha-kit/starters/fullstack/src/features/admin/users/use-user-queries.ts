import {
  keepPreviousData,
  queryOptions,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { qk } from '../api/query-keys';
import type { CreateUserRequest, UpdateUserRequest, UserListParams } from '../types/api';
import { createUser, fetchUser, fetchUsers, resetUserPassword, updateUser } from './users.service';

/** One list page: the page hook and the route loader (prefetch.ts) build it from the same params. */
export const usersListQueryOptions = (params: UserListParams) =>
  queryOptions({
    queryKey: qk.users.list(params),
    queryFn: () => fetchUsers(params),
  });

export function useUsersList(params: UserListParams) {
  return useQuery({
    ...usersListQueryOptions(params),
    // Keep the current page on screen while the next one loads, so the table does not jump.
    placeholderData: keepPreviousData,
  });
}

/** The record being edited, read again when its dialog opens: the row in the table can be minutes old. */
export function useUser(id: string | null) {
  return useQuery({
    queryKey: qk.users.detail(id ?? ''),
    queryFn: () => fetchUser(id ?? ''),
    enabled: id !== null,
    staleTime: 0,
    gcTime: 0,
  });
}

function useInvalidateUsers() {
  const queryClient = useQueryClient();
  return () => {
    void queryClient.invalidateQueries({ queryKey: qk.users.all });
  };
}

export function useCreateUser() {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: (payload: CreateUserRequest) => createUser(payload),
    onSuccess: invalidate,
  });
}

export function useUpdateUser() {
  const invalidate = useInvalidateUsers();
  return useMutation({
    mutationFn: ({
      id,
      payload,
      etag,
    }: {
      id: string;
      payload: UpdateUserRequest;
      etag: string | null;
    }) => updateUser(id, payload, etag),
    onSuccess: invalidate,
  });
}

export function useResetUserPassword() {
  return useMutation({
    mutationFn: ({ id, newPassword }: { id: string; newPassword: string }) =>
      resetUserPassword(id, newPassword),
  });
}
