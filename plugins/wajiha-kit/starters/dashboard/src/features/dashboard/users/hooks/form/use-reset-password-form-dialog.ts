import { useForm } from 'react-hook-form';
import { applyApiFieldErrors } from '@/api/error/field-errors';
import { useSingleFlight } from '@/hooks/use-single-flight';
import { zodResolver } from '@/lib/vendor/zod-resolver';
import {
  resetPasswordSchema,
  type ResetPasswordValues,
} from '../../validations/validations';
import { useResetUserPassword } from '../query/use-user-mutations';

export function useResetPasswordFormDialog(userId: string, onDone: () => void) {
  const reset = useResetUserPassword();
  const flight = useSingleFlight();
  const form = useForm<ResetPasswordValues>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: { newPassword: '' },
  });

  const submit = form.handleSubmit(({ newPassword }) => {
    if (!flight.start()) {
      return;
    }
    reset.mutate(
      { id: userId, newPassword },
      {
        onSuccess: onDone,
        onError: (error) => {
          applyApiFieldErrors(error, form.setError, ['newPassword']);
        },
        onSettled: flight.end,
      },
    );
  });

  return {
    form,
    isPending: reset.isPending,
    submit: () => {
      void submit();
    },
  };
}
