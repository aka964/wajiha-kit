import { useMutation, useQueryClient } from '@tanstack/react-query';
import { qk } from '@/constants/query-keys';
import {
  createUser,
  resetUserPassword,
  updateUser,
} from '../../services/users.service';
import type { NewUserPayload, UserPayload } from '../../types/types';

export function useCreateUser() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (payload: NewUserPayload) => createUser(payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: qk.users.all }),
  });
}

export function useUpdateUser() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (vars: {
      id: string;
      payload: UserPayload;
      etag: string | null;
    }) => updateUser(vars.id, vars.payload, vars.etag),
    onSuccess: () => qc.invalidateQueries({ queryKey: qk.users.all }),
  });
}

export function useResetUserPassword() {
  return useMutation({
    mutationFn: (vars: { id: string; newPassword: string }) =>
      resetUserPassword(vars.id, { newPassword: vars.newPassword }),
  });
}
