import { useCallback, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useCan } from '@/components/auth/can';
import { PERMS } from '@/constants/permissions';
import { useListExport } from '@/hooks/use-list-export';
import { useClampPage } from '@/hooks/use-list-search';
import { useMe } from '@/hooks/use-me';
import { toPageCount, toTableStatus } from '@/utils/table-state';
import { getUserColumns } from '../components/user-columns';
import { fetchUsers } from '../services/users.service';
import type { UserRow } from '../types/types';
import { toUserListParams } from '../utils/list-params';
import { getUserExportColumns } from '../utils/user-export-columns';
import { useUserFilters } from './filter/use-user-filters';
import type { UserFormMode } from './form/use-user-form-dialog';
import { useUsersList } from './query/use-users-list';
import { getUserRowActions } from './user-actions';

const NO_ROWS: UserRow[] = [];

/** Which dialog is open: one union, never three booleans. */
type UserDialogState =
  | { kind: 'closed' }
  | UserFormMode
  | { kind: 'reset-password'; person: UserRow };

export function getUserRowId(row: UserRow): string {
  return row.id;
}

/** Everything the users list needs; the container only renders it. */
export function useUsersListPage() {
  const { t } = useTranslation();
  const can = useCan();
  const ownId = useMe().data?.userId;
  const filters = useUserFilters();
  const params = toUserListParams(filters.search);
  const query = useUsersList(params);
  const [dialog, setDialog] = useState<UserDialogState>({ kind: 'closed' });
  const canUpdate = can(PERMS.user.update);

  const getActions = useCallback(
    (row: UserRow) =>
      getUserRowActions(row, {
        t,
        can,
        ownId,
        onEdit: (target) => {
          setDialog({ kind: 'edit', userId: target.id });
        },
        onResetPassword: (person) => {
          setDialog({ kind: 'reset-password', person });
        },
      }),
    [t, can, ownId],
  );
  const columns = useMemo(
    () =>
      getUserColumns({
        t,
        showActions: canUpdate,
        getActions,
      }),
    [t, canUpdate, getActions],
  );

  useClampPage(filters.search.page, toPageCount(query.data), filters.goToPage);

  const exportColumns = useMemo(() => getUserExportColumns(t), [t]);
  const exportExcel = useListExport({
    fileName: 'users',
    sheetName: t('users.title'),
    columns: exportColumns,
    params,
    fetchAll: fetchUsers,
    total: query.data?.total,
  });

  return {
    t,
    rows: query.data?.items ?? NO_ROWS,
    rowCount: query.data?.total,
    status: toTableStatus(query),
    retry: () => {
      void query.refetch();
    },
    columns,
    pagination: filters.pagination,
    sorting: filters.sorting,
    setPagination: filters.setPagination,
    setSorting: filters.setSorting,
    hasFilters: filters.hasFilters,
    clearFilters: filters.clear,
    canCreate: can(PERMS.user.create),
    openCreate: () => {
      setDialog({ kind: 'create' });
    },
    exportExcel,
    dialog,
    closeDialog: () => {
      setDialog({ kind: 'closed' });
    },
  };
}
