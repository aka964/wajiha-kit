import type { UserListParams } from '../types/types';
import type { UserSearch } from '../validations/search';

/** Only the fields the request uses: loaderDeps and the query key both come from here. */
export function toUserListParams(search: UserSearch): UserListParams {
  return {
    page: search.page,
    pageSize: search.pageSize,
    sort: search.sort,
    q: search.q,
    role: search.role,
    status: search.status,
  };
}
