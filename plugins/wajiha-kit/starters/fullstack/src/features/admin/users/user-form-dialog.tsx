import type { Control } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { FormDialog } from '@/components/dialog/form-dialog';
import { SelectField } from '@/components/fields/select-field';
import { SwitchField } from '@/components/fields/switch-field';
import { TextField } from '@/components/fields/text-field';
import { roleLabel, ROLES } from '../constants/roles';
import type { UserValues } from './validations';

export type UserFormDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  isEditing: boolean;
  /** The signed-in user's own account: only the name is open. */
  isOwn: boolean;
  control: Control<UserValues>;
  isPending: boolean;
  isReady: boolean;
  onSubmit: () => void;
};

export function UserFormDialog({
  open,
  onOpenChange,
  isEditing,
  isOwn,
  control,
  isPending,
  isReady,
  onSubmit,
}: UserFormDialogProps) {
  const { t } = useTranslation();
  const editHint = isOwn ? t('users.ownHint') : t('users.editHint');
  return (
    <FormDialog
      open={open}
      onOpenChange={onOpenChange}
      title={isEditing ? t('users.editTitle') : t('users.createTitle')}
      description={isEditing ? editHint : t('users.createHint')}
      isPending={isPending}
      canSubmit={!isPending && isReady}
      submitLabel={t('ui.save')}
      cancelLabel={t('ui.cancel')}
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      <div className="gap-row grid items-start sm:grid-cols-2">
        <TextField
          control={control}
          name="name"
          label={t('users.fieldName')}
          autoComplete="off"
          maxLength={150}
          required
        />
        <TextField
          control={control}
          name="username"
          label={t('users.fieldUsername')}
          autoComplete="off"
          dir="ltr"
          maxLength={100}
          disabled={isEditing}
          required={!isEditing}
        />
        {isEditing ? null : (
          <TextField
            control={control}
            name="password"
            type="password"
            label={t('users.fieldPassword')}
            autoComplete="new-password"
            dir="ltr"
            required
          />
        )}
        <SelectField
          control={control}
          name="role"
          label={t('users.fieldRole')}
          placeholder={t('users.rolePlaceholder')}
          options={ROLES.map((role) => ({ value: role, label: t(roleLabel(role)) }))}
          disabled={isOwn}
          required
        />
        {isEditing ? (
          <div className="sm:col-span-2">
            <SwitchField
              control={control}
              name="isActive"
              label={t('users.fieldActive')}
              description={t('users.activeHint')}
              disabled={isOwn}
            />
          </div>
        ) : null}
      </div>
    </FormDialog>
  );
}
