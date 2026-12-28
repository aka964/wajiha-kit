import { createColumnHelper } from '@tanstack/react-table';
import type { TFunction } from 'i18next';
import { DataBadge } from '@/components/table/data-badge';
import {
  DataTableRowActions,
  type RowAction,
} from '@/components/table/data-table-row-actions';
import type { DataTableFeatures } from '@/components/table/table-features';
import { formatDate } from '@/utils/format';
import { activeBadge } from '@/utils/status-tones';
import type { UserRow } from '../types/types';

const helper = createColumnHelper<DataTableFeatures, UserRow>();

interface UserColumnsDeps {
  t: TFunction;
  /** Only for a user who may change someone. */
  showActions: boolean;
  getActions: (row: UserRow) => RowAction[];
}

/** Column ids that sort are the backend's sort keys; everything else has sorting off. */
export function getUserColumns({
  t,
  showActions,
  getActions,
}: UserColumnsDeps) {
  return helper.columns([
    helper.accessor('name', {
      id: 'name',
      header: t('users.fields.name'),
      cell: ({ getValue }) => (
        <span title={getValue()} className="text-text-primary block truncate">
          {getValue()}
        </span>
      ),
      meta: { primary: true },
    }),
    helper.accessor('username', {
      id: 'username',
      header: t('users.fields.username'),
      cell: ({ getValue }) => <span dir="ltr">{getValue()}</span>,
      meta: { hideBelow: 'md' },
    }),
    helper.accessor('role', {
      header: t('users.fields.role'),
      enableSorting: false,
      cell: ({ getValue }) => t(`shell.roles.${getValue()}`),
      meta: { hideBelow: 'md' },
    }),
    helper.accessor('createdAt', {
      id: 'createdAt',
      header: t('users.fields.createdAt'),
      cell: ({ getValue }) => <span dir="ltr">{formatDate(getValue())}</span>,
      meta: { hideBelow: 'lg' },
    }),
    helper.accessor('isActive', {
      id: 'status',
      header: t('users.fields.status'),
      enableSorting: false,
      cell: ({ getValue }) => {
        const badge = activeBadge(getValue());
        return (
          <DataBadge tone={badge.tone} shape="pill">
            {t(badge.labelKey)}
          </DataBadge>
        );
      },
    }),
    ...(showActions
      ? [
          helper.display({
            id: 'actions',
            enableSorting: false,
            header: () => (
              <span className="sr-only">{t('common.actions')}</span>
            ),
            cell: ({ row }) => (
              <DataTableRowActions actions={getActions(row.original)} />
            ),
            meta: { align: 'end' },
          }),
        ]
      : []),
  ]);
}
