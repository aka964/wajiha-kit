import type { TFunction } from 'i18next';
import { DataBadge } from '@/components/table/data-badge';
import { DataTableRowActions } from '@/components/table/data-table-row-actions';
import { activeBadge } from '@/components/table/status-tones';
import type { Column } from '@/components/table/types';
import type { Locale } from '@/shared/lib/i18n/languages';
import { roleLabel } from '../constants/roles';
import { formatShortDate } from '../lib/format';
import type { User } from '../types/api';
import { getUserRowActions } from './user-actions';

type ColumnArgs = {
  t: TFunction;
  locale: Locale;
  canUpdate: boolean;
  ownId: string | undefined;
  onEdit: (row: User) => void;
  onResetPassword: (row: User) => void;
};

export function getUserColumns({
  t,
  locale,
  canUpdate,
  ownId,
  onEdit,
  onResetPassword,
}: ColumnArgs): Column<User>[] {
  const columns: Column<User>[] = [
    {
      id: 'name',
      header: t('users.columnName'),
      accessor: (row) => row.name,
      cell: (row) => <span className="text-text-primary">{row.name}</span>,
    },
    {
      id: 'username',
      header: t('users.columnUsername'),
      accessor: (row) => row.username,
      cell: (row) => <span dir="ltr">{row.username}</span>,
    },
    {
      id: 'role',
      header: t('users.columnRole'),
      accessor: (row) => row.role,
      cell: (row) => t(roleLabel(row.role)),
    },
    {
      id: 'createdAt',
      header: t('users.columnCreated'),
      accessor: (row) => row.createdAt,
      cell: (row) => formatShortDate(row.createdAt, locale),
    },
    {
      id: 'status',
      header: t('users.columnStatus'),
      accessor: (row) => row.isActive,
      cell: (row) => {
        const badge = activeBadge(row.isActive);
        return (
          <DataBadge tone={badge.tone} shape="pill">
            {t(badge.labelKey)}
          </DataBadge>
        );
      },
    },
  ];
  if (canUpdate) {
    columns.push({
      id: 'actions',
      header: <span className="sr-only">{t('ui.actions')}</span>,
      align: 'end',
      cell: (row) => (
        <DataTableRowActions
          actions={getUserRowActions({ t, row, canUpdate, ownId, onEdit, onResetPassword })}
        />
      ),
    });
  }
  return columns;
}
