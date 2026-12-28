import type { TFunction } from 'i18next';
import type { ExportColumn } from '@/types/export';
import { formatDateTime } from '@/utils/format';
import { activeBadge } from '@/utils/status-tones';
import type { UserRow } from '../types/types';

/** Excel columns of the users list, with the on-screen labels. */
export function getUserExportColumns(t: TFunction): ExportColumn<UserRow>[] {
  return [
    { header: t('users.fields.username'), value: (row) => row.username },
    { header: t('users.fields.name'), value: (row) => row.name },
    {
      header: t('users.fields.role'),
      value: (row) => t(`shell.roles.${row.role}`),
    },
    {
      header: t('users.fields.status'),
      value: (row) => t(activeBadge(row.isActive).labelKey),
    },
    {
      header: t('users.fields.createdAt'),
      value: (row) => formatDateTime(row.createdAt),
    },
  ];
}
