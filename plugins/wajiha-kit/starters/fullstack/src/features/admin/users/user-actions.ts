import type { TFunction } from 'i18next';
import type { RowAction } from '@/components/table/data-table-row-actions';
import { Lock, Pencil } from '@/components/ui/icons';
import { isRole } from '../constants/roles';
import type { CreateUserRequest, UpdateUserRequest, User } from '../types/api';
import type { UserValues } from './validations';

/** A role this app does not know is left for the user to choose. */
export function toUserFormValues(row: User): UserValues {
  return {
    username: row.username,
    password: '',
    name: row.name,
    role: isRole(row.role) ? row.role : '',
    isActive: row.isActive,
  };
}

export function toCreatePayload(values: UserValues): CreateUserRequest {
  return {
    username: values.username.trim(),
    name: values.name.trim(),
    role: values.role,
    // Not trimmed: a space is part of a password.
    password: values.password,
  };
}

export function toUpdatePayload(values: UserValues): UpdateUserRequest {
  return { name: values.name.trim(), role: values.role, isActive: values.isActive };
}

type RowActionArgs = {
  t: TFunction;
  row: User;
  canUpdate: boolean;
  /** The signed-in user: nobody resets their own password here, the settings ask for the current one. */
  ownId: string | undefined;
  onEdit: (row: User) => void;
  onResetPassword: (row: User) => void;
};

/** The actions a row offers. No permission, no button (the API still checks). */
export function getUserRowActions({
  t,
  row,
  canUpdate,
  ownId,
  onEdit,
  onResetPassword,
}: RowActionArgs): RowAction[] {
  if (!canUpdate) {
    return [];
  }
  const actions: RowAction[] = [
    {
      id: 'edit',
      label: t('users.edit'),
      icon: Pencil,
      onSelect: () => {
        onEdit(row);
      },
    },
  ];
  if (row.id !== ownId) {
    actions.push({
      id: 'reset-password',
      label: t('users.resetPassword'),
      icon: Lock,
      onSelect: () => {
        onResetPassword(row);
      },
    });
  }
  return actions;
}
