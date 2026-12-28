import { createFileRoute, stripSearchParams } from '@tanstack/react-router';
import { PERMS } from '@/constants/permissions';
import UsersListContainer from '@/features/dashboard/users';
import { usersListQueryOptions } from '@/features/dashboard/users/hooks/query/use-users-list';
import { toUserListParams } from '@/features/dashboard/users/utils/list-params';
import {
  defaultUserSearch,
  userSearchSchema,
} from '@/features/dashboard/users/validations/search';
import { requirePermission } from '@/guards/route-guards';
import { loadFeatureLocale } from '@/lib/i18n/i18n';

export const Route = createFileRoute('/_app/users/')({
  validateSearch: userSearchSchema,
  search: { middlewares: [stripSearchParams(defaultUserSearch)] },
  beforeLoad: () => {
    requirePermission(PERMS.user.view);
  },
  loaderDeps: ({ search }) => toUserListParams(search),
  loader: ({ context, deps }) => {
    // Start the fetch, do not wait: the table keeps the previous page meanwhile.
    void context.queryClient
      .query(usersListQueryOptions(deps))
      .catch(() => null);
    return loadFeatureLocale('dashboard/users');
  },
  component: UsersListContainer,
});
