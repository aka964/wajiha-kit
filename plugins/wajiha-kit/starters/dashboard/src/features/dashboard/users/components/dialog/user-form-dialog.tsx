import { useTranslation } from 'react-i18next';
import { FormDialog } from '@/components/dialog/form-dialog';
import { FormDialogBody } from '@/components/dialog/form-dialog-body';
import { ReadOnlyField } from '@/components/fields/read-only-field';
import { SelectField } from '@/components/fields/select-field';
import { SwitchField } from '@/components/fields/switch-field';
import { TextField } from '@/components/fields/text-field';
import { AuditLogButton } from '@/components/shared/audit-log-button';
import { Form } from '@/components/ui/form';
import { AUDIT_ENTITY } from '@/constants/audit-entities';
import { ROLES } from '@/constants/roles';
import { activeBadge } from '@/utils/status-tones';
import {
  useUserFormDialog,
  type UserFormMode,
} from '../../hooks/form/use-user-form-dialog';
import type { UserRow } from '../../types/types';

interface UserFormDialogProps {
  /** Render with `key` = mode + id so each opening starts clean. */
  mode: UserFormMode;
  onClose: () => void;
}

export function UserFormDialog({ mode, onClose }: UserFormDialogProps) {
  const { t } = useTranslation();
  const dialog = useUserFormDialog(mode, onClose);
  const { control } = dialog.form;
  const { person } = dialog;
  const description = dialog.isEditing
    ? t('users.dialog.editDescription')
    : t('users.dialog.createDescription');

  return (
    <Form {...dialog.form}>
      <FormDialog
        open
        onOpenChange={(open) => {
          if (!open) {
            onClose();
          }
        }}
        title={
          dialog.isEditing
            ? t('users.dialog.editTitle')
            : t('users.dialog.createTitle')
        }
        description={
          dialog.isOwnAccount ? t('users.dialog.ownDescription') : description
        }
        isPending={dialog.isPending}
        canSubmit={!dialog.isLoading && !dialog.loadFailed}
        onSubmit={dialog.submit}
        footerExtra={
          person ? (
            <AuditLogButton
              entity={AUDIT_ENTITY.user}
              entityId={person.id}
              variant="ghost"
            />
          ) : null
        }
      >
        <FormDialogBody
          isLoading={dialog.isLoading}
          loadFailed={dialog.loadFailed}
        >
          <TextField
            control={control}
            name="name"
            label={t('users.fields.name')}
            autoComplete="off"
            maxLength={150}
            required
          />
          {person ? (
            <ReadOnlyField
              label={t('users.fields.username')}
              value={person.username}
              locked={t('users.hints.usernameFixed')}
              dir="ltr"
            />
          ) : (
            <>
              <TextField
                control={control}
                name="username"
                label={t('users.fields.username')}
                placeholder={t('users.hints.username')}
                autoComplete="off"
                dir="ltr"
                maxLength={100}
                required
              />
              <TextField
                control={control}
                name="password"
                label={t('users.fields.password')}
                placeholder={t('users.hints.password')}
                type="password"
                autoComplete="new-password"
                required
              />
            </>
          )}
          {person && dialog.isOwnAccount ? (
            <OwnAccess person={person} />
          ) : (
            <AccessFields dialog={dialog} />
          )}
        </FormDialogBody>
      </FormDialog>
    </Form>
  );
}

/** The signed-in user's own access, shown but closed. */
function OwnAccess({ person }: { person: UserRow }) {
  const { t } = useTranslation();
  const locked = t('users.hints.ownAccess');
  return (
    <>
      <ReadOnlyField
        label={t('users.fields.role')}
        value={t(`shell.roles.${person.role}`)}
        locked={locked}
      />
      <ReadOnlyField
        label={t('users.fields.status')}
        value={t(activeBadge(person.isActive).labelKey)}
        locked={locked}
      />
    </>
  );
}

function AccessFields({
  dialog,
}: {
  dialog: ReturnType<typeof useUserFormDialog>;
}) {
  const { t } = useTranslation();
  const { control } = dialog.form;

  return (
    <>
      <SelectField
        control={control}
        name="role"
        label={t('users.fields.role')}
        options={ROLES.map((value) => ({
          value,
          label: t(`shell.roles.${value}`),
        }))}
        required
      />
      {dialog.isEditing ? (
        <div className="sm:col-span-2">
          <SwitchField
            control={control}
            name="isActive"
            label={t('users.fields.isActive')}
            description={t('users.hints.isActive')}
          />
        </div>
      ) : null}
    </>
  );
}
