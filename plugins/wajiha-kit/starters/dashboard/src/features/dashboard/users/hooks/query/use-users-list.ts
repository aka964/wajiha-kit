import {
  keepPreviousData,
  queryOptions,
  useQuery,
} from '@tanstack/react-query';
import { qk } from '@/constants/query-keys';
import { fetchUsers } from '../../services/users.service';
import type { UserListParams } from '../../types/types';

/** Shared by the route loader (prefetch) and the page (read). */
export function usersListQueryOptions(params: UserListParams) {
  return queryOptions({
    queryKey: qk.users.list(params),
    // The signal aborts the request when the page or the params change.
    queryFn: ({ signal }) => fetchUsers(params, { signal }),
    // The previous page stays on screen while the next one loads.
    placeholderData: keepPreviousData,
  });
}

export function useUsersList(params: UserListParams) {
  return useQuery(usersListQueryOptions(params));
}
