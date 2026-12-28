import { useTranslation } from 'react-i18next';
import { FormDialog } from '@/components/dialog/form-dialog';
import { TextField } from '@/components/fields/text-field';
import { Form } from '@/components/ui/form';
import { useChangePassword } from '../hooks/use-change-password';

export function ChangePasswordDialog({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation();
  const dialog = useChangePassword(onClose);
  const { control } = dialog.form;

  return (
    <Form {...dialog.form}>
      <FormDialog
        open
        onOpenChange={(open) => {
          if (!open) {
            onClose();
          }
        }}
        title={t('changePassword.title')}
        description={t('changePassword.description')}
        isPending={dialog.isPending}
        canSubmit
        onSubmit={dialog.submit}
      >
        <div className="flex flex-col gap-4">
          <TextField
            control={control}
            name="currentPassword"
            type="password"
            label={t('changePassword.current')}
            autoComplete="current-password"
            dir="ltr"
            required
          />
          <TextField
            control={control}
            name="newPassword"
            type="password"
            label={t('changePassword.new')}
            autoComplete="new-password"
            dir="ltr"
            required
          />
          <TextField
            control={control}
            name="repeatPassword"
            type="password"
            label={t('changePassword.repeat')}
            autoComplete="new-password"
            dir="ltr"
            required
          />
        </div>
      </FormDialog>
    </Form>
  );
}
