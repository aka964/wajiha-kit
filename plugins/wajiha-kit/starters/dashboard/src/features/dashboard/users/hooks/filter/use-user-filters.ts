import { getRouteApi } from '@tanstack/react-router';
import { useCallback } from 'react';
import { ROLES } from '@/constants/roles';
import { useListSearch, type UpdateSearch } from '@/hooks/use-list-search';
import { defaultUserSearch, type UserSearch } from '../../validations/search';

const routeApi = getRouteApi('/_app/users/');

const FILTER_KEYS = ['q', 'role', 'status'] as const;

export function toRoleFilter(value: string): UserSearch['role'] {
  return ROLES.find((role) => role === value) ?? 'all';
}

export function toUserStatusFilter(value: string): UserSearch['status'] {
  return value === 'active' || value === 'inactive' ? value : 'all';
}

/** The URL state of the list: pagination, sorting and filters (the URL is the only copy). */
export function useUserFilters() {
  const search = routeApi.useSearch();
  const navigate = routeApi.useNavigate();
  const update: UpdateSearch<UserSearch> = (updater, options) => {
    void navigate({ search: updater, replace: options?.replace });
  };
  const goToPage = useCallback(
    (page: number) => {
      void navigate({ search: (prev) => ({ ...prev, page }), replace: true });
    },
    [navigate],
  );
  return {
    search,
    goToPage,
    ...useListSearch({
      search,
      defaults: defaultUserSearch,
      filterKeys: FILTER_KEYS,
      update,
    }),
  };
}
