import { queryOptions, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { qk } from '../api/query-keys';
import { useAuthStore } from '../store/auth-store';
import { fetchMe, renameMe } from './settings.service';
import type { ProfileValues } from './validations';

export const profileQueryOptions = () => queryOptions({ queryKey: qk.me, queryFn: fetchMe });

export function useProfile() {
  return useQuery(profileQueryOptions());
}

/** Saving puts the answer in the cache and keeps the name in the top bar in step. */
export function useSaveProfile() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (values: ProfileValues) => renameMe(values),
    onSuccess: (saved) => {
      queryClient.setQueryData(qk.me, saved);
      const { user, setUser } = useAuthStore.getState();
      if (user !== null) {
        setUser({ ...user, name: saved.displayName });
      }
    },
  });
}
