import type { TFunction } from 'i18next';
import type { RowAction } from '@/components/table/data-table-row-actions';
import { PERMS, type Permission } from '@/constants/permissions';
import { Lock, Pencil } from '@/lib/icons';
import type { UserRow } from '../types/types';

interface UserActionDeps {
  t: TFunction;
  /** From `useCan()`: reactive, so the actions follow a permission change. */
  can: (permission: Permission) => boolean;
  /** The signed-in user: nobody resets their own password here. */
  ownId: string | null | undefined;
  onEdit: (row: UserRow) => void;
  onResetPassword: (row: UserRow) => void;
}

export function getUserRowActions(
  row: UserRow,
  { t, can, ownId, onEdit, onResetPassword }: UserActionDeps,
): RowAction[] {
  if (!can(PERMS.user.update)) {
    return [];
  }
  const { name } = row;
  return [
    {
      id: 'edit',
      label: t('users.actions.editRow', { name }),
      icon: Pencil,
      onSelect: () => {
        onEdit(row);
      },
    },
    {
      id: 'reset-password',
      label: t('users.actions.resetPasswordRow', { name }),
      icon: Lock,
      disabledReason:
        row.id === ownId ? t('users.actions.ownPassword') : undefined,
      onSelect: () => {
        onResetPassword(row);
      },
    },
  ];
}
