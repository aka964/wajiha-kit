import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { DataTable } from '@/components/table/data-table';
import { ListFiltersBar } from '@/components/table/list-filters-bar';
import { Button } from '@/components/ui/button';
import { Form } from '@/components/ui/form';
import { Plus } from '@/components/ui/icons';
import { toLocale } from '@/shared/lib/i18n/languages';
import { Can } from '../components/can';
import { PERMS } from '../constants/permissions';
import type { User } from '../types/api';
import { ResetPasswordDialog } from './reset-password-dialog';
import { useUsersPage, type UsersPageProps } from './use-users-page';
import { getUserColumns } from './user-columns';
import { UserFormDialog } from './user-form-dialog';

const rowId = (row: User) => row.id;

export function UsersPage(props: UsersPageProps) {
  const { t, i18n } = useTranslation();
  const locale = toLocale(i18n.language);
  const page = useUsersPage(props);
  const { dialog, resetDialog } = page;

  const columns = useMemo(
    () =>
      getUserColumns({
        t,
        locale,
        canUpdate: page.canUpdate,
        ownId: page.ownId,
        onEdit: dialog.openEdit,
        onResetPassword: resetDialog.request,
      }),
    [t, locale, page.canUpdate, page.ownId, dialog.openEdit, resetDialog.request],
  );

  return (
    <section className="gap-card flex flex-col">
      <header className="gap-row flex flex-wrap items-end justify-between">
        <div>
          <h1 className="page-title">{t('users.title')}</h1>
          <p className="page-subtitle">{t('users.subtitle')}</p>
        </div>
        <Can permission={PERMS.user.create}>
          <Button type="button" onClick={dialog.openCreate}>
            <Plus className="size-4" />
            {t('users.create')}
          </Button>
        </Can>
      </header>

      <div className="surface-card gap-card flex flex-col">
        <ListFiltersBar {...page.toolbar} />
        <DataTable
          embedded
          data={page.rows}
          columns={columns}
          getRowId={rowId}
          isLoading={page.isLoading}
          isError={page.isError}
          errorLabel={page.isForbidden ? t('adminErrors.forbidden') : t('users.loadError')}
          {...(page.isForbidden ? {} : { onRetry: page.refetch })}
          serverPagination={page.pagination}
          noResultsLabel={page.isFiltered ? t('users.emptyFiltered') : t('users.empty')}
        />
      </div>

      <Form {...dialog.form}>
        <UserFormDialog
          open={dialog.open}
          onOpenChange={dialog.onOpenChange}
          isEditing={dialog.isEditing}
          isOwn={dialog.isOwn}
          control={dialog.form.control}
          isPending={dialog.isPending}
          isReady={dialog.isReady}
          onSubmit={dialog.submit}
        />
      </Form>

      {resetDialog.user === null ? null : (
        <ResetPasswordDialog
          key={resetDialog.user.id}
          user={resetDialog.user}
          onClose={resetDialog.onClose}
        />
      )}
    </section>
  );
}
