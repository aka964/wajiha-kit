import { skipToken, useQuery } from '@tanstack/react-query';
import { qk } from '@/constants/query-keys';
import { fetchUser } from '../../services/users.service';

/** One person with the version to send back when saving; nothing is read without an id. */
export function useUser(id: string | null) {
  return useQuery({
    queryKey: qk.users.detail(id ?? ''),
    queryFn:
      id === null ? skipToken : ({ signal }) => fetchUser(id, { signal }),
  });
}
