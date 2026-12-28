import { getAdminQueryClient } from '../lib/query-client';
import { usersListQueryOptions } from './use-user-queries';
import { usersListParams, type UsersSearch } from './user-search';

// What a route loader starts while the page's code is still loading (and on hover, with defaultPreload:
// 'intent'). Nothing is awaited: the page renders at once with its own loading, error and empty states and
// finds the request already running, so a loader never blocks or replaces them. A failed prefetch is
// silent; the page asks again and shows the error itself. (A 401 is not lost: the API layer announces it
// and session-events keeps it until AdminRoot listens.)

export function prefetchUsers(search: UsersSearch): void {
  void getAdminQueryClient().prefetchQuery(usersListQueryOptions(usersListParams(search)));
}
