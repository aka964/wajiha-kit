import { createFileRoute } from '@tanstack/react-router';
import { useCallback } from 'react';
import { PERMS } from '@/features/admin/constants/permissions';
import { adminHead } from '@/features/admin/layout/admin-head';
import { UsersPage } from '@/features/admin/users';
import { parseUsersSearch, type UsersSearch } from '@/features/admin/users/user-search';
import { toLocale } from '@/shared/lib/i18n/languages';

export const Route = createFileRoute('/$locale_/admin/_shell/users')({
  validateSearch: parseUsersSearch,
  beforeLoad: async ({ params }) => {
    const { requirePermission } = await import('@/features/admin/guards/route-guards');
    requirePermission(toLocale(params.locale), PERMS.user.read);
  },
  // Starts the list request early (on hover too); the page still shows its own loading state.
  loaderDeps: ({ search }) => search,
  loader: async ({ deps }) => {
    const { prefetchUsers } = await import('@/features/admin/users/prefetch');
    prefetchUsers(deps);
  },
  head: adminHead('users.title'),
  component: UsersRoute,
});

function UsersRoute() {
  const search = Route.useSearch();
  const navigate = Route.useNavigate();
  // Filters and paging replace the history entry: back leaves the page instead of undoing each key.
  const onSearchChange = useCallback(
    (next: UsersSearch) => {
      void navigate({ search: next, replace: true });
    },
    [navigate],
  );
  return <UsersPage search={search} onSearchChange={onSearchChange} />;
}
