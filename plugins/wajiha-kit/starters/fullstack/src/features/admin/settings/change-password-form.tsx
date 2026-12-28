import { useMutation } from '@tanstack/react-query';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { TextField } from '@/components/fields/text-field';
import { Button } from '@/components/ui/button';
import { Form } from '@/components/ui/form';
import { Loader2 } from '@/components/ui/icons';
import { toLocale } from '@/shared/lib/i18n/languages';
import { zodResolver } from '@/shared/lib/vendor/zod-resolver';
import { useEndSession } from '../layout/end-session';
import { reportSaveError } from '../lib/apply-field-errors';
import { changePassword } from './settings.service';
import {
  changePasswordSchema,
  EMPTY_CHANGE_PASSWORD,
  type ChangePasswordValues,
} from './validations';

/** The API ends every session that used the old password, so this one goes to the login page too. */
export function ChangePasswordForm() {
  const { t, i18n } = useTranslation();
  const endSession = useEndSession(toLocale(i18n.language));
  const change = useMutation({ mutationFn: changePassword });
  const form = useForm<ChangePasswordValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: EMPTY_CHANGE_PASSWORD,
  });

  const onSubmit = form.handleSubmit(({ currentPassword, newPassword }) => {
    if (change.isPending) {
      return;
    }
    change.mutate(
      { currentPassword, newPassword },
      {
        onSuccess: () => {
          endSession();
        },
        onError: (error) => {
          reportSaveError(form, error, ['currentPassword', 'newPassword']);
        },
      },
    );
  });

  return (
    <div className="surface-card gap-row flex flex-col">
      <div>
        <h2 className="text-h3">{t('settings.passwordTitle')}</h2>
        <p className="text-b2 text-text-secondary">{t('settings.passwordHint')}</p>
      </div>
      <Form {...form}>
        <form onSubmit={onSubmit} noValidate className="gap-row flex flex-col">
          <TextField
            control={form.control}
            name="currentPassword"
            type="password"
            label={t('settings.currentPassword')}
            autoComplete="current-password"
            dir="ltr"
            required
          />
          <TextField
            control={form.control}
            name="newPassword"
            type="password"
            label={t('settings.newPassword')}
            autoComplete="new-password"
            dir="ltr"
            required
          />
          <TextField
            control={form.control}
            name="repeatPassword"
            type="password"
            label={t('settings.repeatPassword')}
            autoComplete="new-password"
            dir="ltr"
            required
          />
          <div>
            <Button type="submit" disabled={change.isPending}>
              {change.isPending ? <Loader2 className="size-4 animate-spin" /> : null}
              {t('settings.changePassword')}
            </Button>
          </div>
        </form>
      </Form>
    </div>
  );
}
