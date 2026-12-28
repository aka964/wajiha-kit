import { useMutation } from '@tanstack/react-query';
import { useForm } from 'react-hook-form';
import { applyApiFieldErrors } from '@/api/error/field-errors';
import { useLogout } from '@/hooks/use-logout';
import { useSingleFlight } from '@/hooks/use-single-flight';
import { zodResolver } from '@/lib/vendor/zod-resolver';
import { authService } from '@/services/auth.service';
import {
  CHANGE_PASSWORD_FIELDS,
  changePasswordSchema,
  defaultChangePassword,
  type ChangePasswordValues,
} from '../validations/change-password';

/** The API ends every session with the old password, so this one signs out too. */
export function useChangePassword(onDone: () => void) {
  const signOut = useLogout();
  const change = useMutation({ mutationFn: authService.changePassword });
  const flight = useSingleFlight();
  const form = useForm<ChangePasswordValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: defaultChangePassword,
  });

  return {
    form,
    isPending: change.isPending,
    submit: form.handleSubmit(({ currentPassword, newPassword }) => {
      if (!flight.start()) {
        return;
      }
      change.mutate(
        { currentPassword, newPassword },
        {
          onSuccess: () => {
            onDone();
            void signOut();
          },
          onError: (error) => {
            applyApiFieldErrors(error, form.setError, CHANGE_PASSWORD_FIELDS);
          },
          onSettled: flight.end,
        },
      );
    }),
  };
}
