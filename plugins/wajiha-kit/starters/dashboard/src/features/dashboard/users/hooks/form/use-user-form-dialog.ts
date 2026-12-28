import { useForm } from 'react-hook-form';
import { getErrorStatus } from '@/api/error/api-error';
import { applyApiFieldErrors } from '@/api/error/field-errors';
import { useMe } from '@/hooks/use-me';
import { useSingleFlight } from '@/hooks/use-single-flight';
import { zodResolver } from '@/lib/vendor/zod-resolver';
import {
  defaultUserForm,
  USER_FORM_FIELDS,
  userSchema,
  toNewUserPayload,
  toUserFormValues,
  toUserPayload,
  type UserValues,
} from '../../validations/validations';
import { useUser } from '../query/use-user-detail';
import { useCreateUser, useUpdateUser } from '../query/use-user-mutations';

export type UserFormMode =
  | { kind: 'create' }
  | { kind: 'edit'; userId: string };

/**
 * The add/edit form. Mounted per opening (keyed by mode and id), so each
 * opening starts clean. Edit loads the person by id and fills the form when
 * the record arrives; submit stays off until then.
 */
export function useUserFormDialog(mode: UserFormMode, onDone: () => void) {
  const editId = mode.kind === 'edit' ? mode.userId : null;
  const me = useMe();
  const detail = useUser(editId);
  const create = useCreateUser();
  const update = useUpdateUser();
  const form = useForm<UserValues>({
    resolver: zodResolver(userSchema({ isNew: editId === null })),
    defaultValues: defaultUserForm,
    // `values` resets the form once when the record arrives.
    values: detail.data ? toUserFormValues(detail.data) : undefined,
    resetOptions: { keepDirtyValues: true },
  });
  const flight = useSingleFlight();
  const isLoading = me.isPending || (editId !== null && detail.isPending);

  const onError = (error: unknown) => {
    // The client already toasted the summary; put field messages under the inputs.
    applyApiFieldErrors(error, form.setError, USER_FORM_FIELDS);
    if (getErrorStatus(error) === 412) {
      // Someone saved first. Reads the newer record: what the user typed stays,
      // the rest follows it, and the next save sends the new version.
      void detail.refetch();
    }
  };

  const submit = form.handleSubmit((values) => {
    // Enter or a double click while a request is in flight sends nothing. The
    // ref flips at once; `isPending` only after the next render.
    if (isLoading || !flight.start()) {
      return;
    }
    const settle = { onSettled: flight.end };
    if (editId !== null) {
      update.mutate(
        {
          id: editId,
          payload: toUserPayload(values),
          etag: detail.data?.etag ?? null,
        },
        { onSuccess: onDone, onError, ...settle },
      );
      return;
    }
    create.mutate(toNewUserPayload(values), {
      onSuccess: onDone,
      onError,
      ...settle,
    });
  });

  return {
    form,
    person: detail.data,
    isEditing: editId !== null,
    /** Nobody changes their own access: only the name is open. */
    isOwnAccount: editId !== null && me.data?.userId === editId,
    isLoading,
    loadFailed: detail.isError || me.isError,
    isPending: create.isPending || update.isPending,
    submit: () => {
      void submit();
    },
  };
}
