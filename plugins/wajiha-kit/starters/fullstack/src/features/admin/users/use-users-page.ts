import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import type { ResolvedTableFilter, ServerPagination } from '@/components/table/types';
import { useDebouncedValue } from '@/shared/hooks/use-debounced-value';
import { zodResolver } from '@/shared/lib/vendor/zod-resolver';
import { errorStatus } from '../api/errors';
import { useCan } from '../components/can';
import { PERMS } from '../constants/permissions';
import { roleLabel, ROLES } from '../constants/roles';
import { reportSaveError } from '../lib/apply-field-errors';
import { useProfile } from '../settings/use-profile-queries';
import type { User } from '../types/api';
import { useCreateUser, useUser, useUsersList, useUpdateUser } from './use-user-queries';
import { toCreatePayload, toUpdatePayload, toUserFormValues } from './user-actions';
import { USERS_PAGE_SIZE, usersListParams, type UsersSearch } from './user-search';
import { EMPTY_USER, USER_FIELDS, userSchema, type UserValues } from './validations';

export type UsersPageProps = {
  /** The list state from the URL (the route parses it). */
  search: UsersSearch;
  /** Writes a new list state to the URL. */
  onSearchChange: (next: UsersSearch) => void;
};

/** Everything the users page does; index.tsx only lays it out. */
export function useUsersPage({ search, onSearchChange }: UsersPageProps) {
  const { t } = useTranslation();
  const canUpdate = useCan(PERMS.user.update);
  const ownId = useProfile().data?.userId;
  const page = search.page ?? 1;

  // The search box answers every key at once; the URL and the request follow after a short pause.
  // sentQuery is the text the URL holds, so typing and the back button never undo each other.
  const [searchText, setSearchText] = useState(search.q ?? '');
  const debouncedSearch = useDebouncedValue(searchText, 350);
  const sentQuery = useRef(search.q ?? '');
  const latest = useRef({ search, onSearchChange });
  useEffect(() => {
    latest.current = { search, onSearchChange };
  });
  useEffect(() => {
    const next = debouncedSearch.trim();
    if (next === sentQuery.current) {
      return;
    }
    sentQuery.current = next;
    const { search: current, onSearchChange: write } = latest.current;
    write({ ...current, q: next === '' ? undefined : next, page: undefined });
  }, [debouncedSearch]);
  useEffect(() => {
    const fromUrl = search.q ?? '';
    if (fromUrl !== sentQuery.current) {
      sentQuery.current = fromUrl;
      setSearchText(fromUrl);
    }
  }, [search.q]);

  const query = useUsersList(usersListParams(search));
  const total = query.data?.total ?? 0;
  const lastPage = Math.max(1, Math.ceil(total / USERS_PAGE_SIZE));

  // A page past the end (a typed URL, or the last row of the last page was deleted): a real backend answers
  // it with no rows, so go to the last page instead of showing "no users" under a pager that says 3 of 2.
  // Only judged on real data, not on the previous page kept on screen while this one loads.
  const settled = query.isSuccess && !query.isPlaceholderData && !query.isFetching;
  useEffect(() => {
    if (settled && page > lastPage) {
      onSearchChange({ ...search, page: lastPage === 1 ? undefined : lastPage });
    }
  }, [settled, page, lastPage, search, onSearchChange]);

  const pagination: ServerPagination = {
    page: page - 1,
    pageSize: USERS_PAGE_SIZE,
    total,
    totalPages: lastPage,
    onPageChange: (index) => {
      onSearchChange({ ...search, page: index === 0 ? undefined : index + 1 });
    },
  };

  const filters: ResolvedTableFilter[] = useMemo(
    () => [
      {
        id: 'role',
        label: t('users.filterRole'),
        options: ROLES.map((role) => ({ value: role, label: t(roleLabel(role)) })),
      },
      {
        id: 'status',
        label: t('users.filterStatus'),
        options: [
          { value: 'active', label: t('ui.active') },
          { value: 'inactive', label: t('ui.inactive') },
        ],
      },
    ],
    [t],
  );

  const onFilterChange = useCallback(
    (id: string, value: string) => {
      if (id === 'role') {
        onSearchChange({ ...search, role: value === '' ? undefined : value, page: undefined });
      }
      if (id === 'status') {
        const status = value === 'active' || value === 'inactive' ? value : undefined;
        onSearchChange({ ...search, status, page: undefined });
      }
    },
    [onSearchChange, search],
  );

  const clearFilters = useCallback(() => {
    setSearchText('');
    onSearchChange({});
  }, [onSearchChange]);

  // Create / edit dialog.
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<User | null>(null);
  const form = useForm<UserValues>({
    resolver: zodResolver(userSchema(editing === null)),
    defaultValues: EMPTY_USER,
  });
  // The dialog shows the row at once and follows the record when it arrives; what the user typed stays.
  const record = useUser(dialogOpen && editing !== null ? editing.id : null);
  const { reset } = form;
  useEffect(() => {
    if (record.data !== undefined) {
      reset(toUserFormValues(record.data), { keepDirtyValues: true });
    }
  }, [record.data, reset]);
  const create = useCreateUser();
  const update = useUpdateUser();

  const openCreate = useCallback(() => {
    setEditing(null);
    form.reset(EMPTY_USER);
    setDialogOpen(true);
  }, [form]);

  const openEdit = useCallback(
    (row: User) => {
      setEditing(row);
      form.reset(toUserFormValues(row));
      setDialogOpen(true);
    },
    [form],
  );

  const closeDialog = () => {
    setDialogOpen(false);
  };

  // The dialog stays open on an error: the backend's field errors appear under the inputs.
  const onError = (error: unknown) => {
    reportSaveError(form, error, USER_FIELDS);
    if (errorStatus(error) === 412) {
      // Someone saved first: read the newer record, so the next save starts from it.
      void record.refetch();
    }
  };

  const submit = form.handleSubmit((values) => {
    if (editing === null) {
      create.mutate(toCreatePayload(values), { onSuccess: closeDialog, onError });
    } else {
      update.mutate(
        { id: editing.id, payload: toUpdatePayload(values), etag: record.data?.etag ?? null },
        { onSuccess: closeDialog, onError },
      );
    }
  });

  const [resetting, setResetting] = useState<User | null>(null);

  return {
    canUpdate,
    ownId,
    rows: query.data?.items ?? [],
    isLoading: query.isLoading,
    isError: query.isError,
    /** The API said 403 for the list: show "no access", a retry cannot help. */
    isForbidden: errorStatus(query.error) === 403,
    refetch: () => {
      void query.refetch();
    },
    pagination,
    isFiltered: search.q !== undefined || search.role !== undefined || search.status !== undefined,
    toolbar: {
      search: searchText,
      onSearchChange: setSearchText,
      searchPlaceholder: t('users.searchPlaceholder'),
      filters,
      filterValues: { role: search.role ?? '', status: search.status ?? '' },
      onFilterChange,
      onClearFilters: clearFilters,
      isDirty: searchText !== '' || search.role !== undefined || search.status !== undefined,
    },
    dialog: {
      open: dialogOpen,
      isEditing: editing !== null,
      isOwn: editing !== null && editing.id === ownId,
      form,
      isPending: create.isPending || update.isPending,
      /** Nothing is saved before the record, and with it its version, is here. */
      isReady: editing === null || record.data !== undefined,
      openCreate,
      openEdit,
      onOpenChange: setDialogOpen,
      submit: () => {
        void submit();
      },
    },
    resetDialog: {
      user: resetting,
      request: setResetting,
      onClose: () => {
        setResetting(null);
      },
    },
  };
}
