import { useTranslation } from 'react-i18next';
import { FormDialog } from '@/components/dialog/form-dialog';
import { TextField } from '@/components/fields/text-field';
import { Form } from '@/components/ui/form';
import { useResetPasswordFormDialog } from '../../hooks/form/use-reset-password-form-dialog';
import type { UserRow } from '../../types/types';
import { PASSWORD_MAX } from '../../validations/validations';

interface ResetPasswordFormDialogProps {
  person: UserRow;
  onClose: () => void;
}

export function ResetPasswordFormDialog({
  person,
  onClose,
}: ResetPasswordFormDialogProps) {
  const { t } = useTranslation();
  const dialog = useResetPasswordFormDialog(person.id, onClose);
  return (
    <Form {...dialog.form}>
      <FormDialog
        open
        size="sm"
        onOpenChange={(open) => {
          if (!open) {
            onClose();
          }
        }}
        title={t('users.password.title')}
        description={t('users.password.description', { name: person.name })}
        isPending={dialog.isPending}
        canSubmit
        submitLabel={t('users.password.submit')}
        onSubmit={dialog.submit}
      >
        <TextField
          control={dialog.form.control}
          name="newPassword"
          label={t('users.fields.newPassword')}
          placeholder={t('users.hints.password')}
          type="password"
          autoComplete="new-password"
          maxLength={PASSWORD_MAX}
          required
        />
      </FormDialog>
    </Form>
  );
}
