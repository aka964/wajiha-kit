import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { FormDialog } from '@/components/dialog/form-dialog';
import { TextField } from '@/components/fields/text-field';
import { Form } from '@/components/ui/form';
import { zodResolver } from '@/shared/lib/vendor/zod-resolver';
import { reportSaveError } from '../lib/apply-field-errors';
import type { User } from '../types/api';
import { useResetUserPassword } from './use-user-queries';
import { resetPasswordSchema, type ResetPasswordValues } from './validations';

/** Render it with `key={user.id}`: each opening starts empty. */
export function ResetPasswordDialog({ user, onClose }: { user: User; onClose: () => void }) {
  const { t } = useTranslation();
  const reset = useResetUserPassword();
  const form = useForm<ResetPasswordValues>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: { newPassword: '' },
  });
  const submit = form.handleSubmit(({ newPassword }) => {
    reset.mutate(
      { id: user.id, newPassword },
      {
        onSuccess: onClose,
        onError: (error) => {
          reportSaveError(form, error, ['newPassword']);
        },
      },
    );
  });

  return (
    <Form {...form}>
      <FormDialog
        open
        onOpenChange={(open) => {
          if (!open) {
            onClose();
          }
        }}
        title={t('users.resetPassword')}
        description={t('users.resetHint', { name: user.name })}
        isPending={reset.isPending}
        canSubmit={!reset.isPending}
        submitLabel={t('ui.save')}
        cancelLabel={t('ui.cancel')}
        onSubmit={(event) => {
          event.preventDefault();
          void submit();
        }}
      >
        <TextField
          control={form.control}
          name="newPassword"
          type="password"
          label={t('users.fieldNewPassword')}
          autoComplete="new-password"
          dir="ltr"
          required
        />
      </FormDialog>
    </Form>
  );
}
