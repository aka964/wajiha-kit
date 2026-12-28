import type { UserListParams } from '../types/api';

/**
 * The list state that lives in the URL (?q=&role=&status=&page=), so a filtered page can be shared, reloaded
 * and walked with the back button. Unknown or broken values are dropped, never trusted.
 */
export type UsersSearch = {
  q?: string;
  /** Any word: this file imports nothing (the public pages carry it), and an unknown role finds nobody. */
  role?: string;
  status?: 'active' | 'inactive';
  /** 1-based, like the URL a person reads. */
  page?: number;
};

export const USERS_PAGE_SIZE = 10;

export function parseUsersSearch(raw: Record<string, unknown>): UsersSearch {
  const search: UsersSearch = {};
  if (typeof raw['q'] === 'string' && raw['q'].trim() !== '') {
    search.q = raw['q'].trim().slice(0, 100);
  }
  if (typeof raw['role'] === 'string' && /^[\w-]{1,50}$/.test(raw['role'])) {
    search.role = raw['role'];
  }
  if (raw['status'] === 'active' || raw['status'] === 'inactive') {
    search.status = raw['status'];
  }
  const page = Number(raw['page']);
  if (Number.isInteger(page) && page > 1) {
    search.page = page;
  }
  return search;
}

/** The request for a list state: the page hook and the route loader both use it, so they share one cache entry. */
export function usersListParams(search: UsersSearch): UserListParams {
  return {
    q: search.q,
    role: search.role,
    isActive: search.status === undefined ? undefined : search.status === 'active',
    page: search.page ?? 1,
    pageSize: USERS_PAGE_SIZE,
  };
}
