import { Breadcrumb } from '@/components/shared/breadcrumb';
import { PageHeader } from '@/components/shared/page-header';
import { DataTable } from '@/components/table/data-table';
import { ExportExcelButton } from '@/components/table/export-excel-button';
import { Button } from '@/components/ui/button';
import { Plus } from '@/lib/icons';
import { PAGE_SIZES } from '@/lib/list-search';
import { ResetPasswordFormDialog } from './components/dialog/reset-password-form-dialog';
import { UserFormDialog } from './components/dialog/user-form-dialog';
import { UserFilterBar } from './components/user-filter-bar';
import { getUserRowId, useUsersListPage } from './hooks/use-list-page';

export default function UsersListContainer() {
  const page = useUsersListPage();
  const { t, dialog } = page;

  const createButton = page.canCreate ? (
    <Button type="button" onClick={page.openCreate}>
      <Plus className="size-4" />
      {t('users.create')}
    </Button>
  ) : null;

  return (
    <section className="gap-card flex flex-col">
      <PageHeader
        breadcrumb={
          <Breadcrumb current={t('users.title')}>
            <span>{t('nav.groups.settings')}</span>
          </Breadcrumb>
        }
        title={t('users.title')}
        subtitle={t('users.subtitle')}
        actions={
          <>
            <ExportExcelButton {...page.exportExcel} />
            {createButton}
          </>
        }
      />

      <div className="surface-card gap-card flex flex-col">
        <UserFilterBar />
        <DataTable
          caption={t('users.caption')}
          columns={page.columns}
          rows={page.rows}
          rowCount={page.rowCount}
          getRowId={getUserRowId}
          pagination={page.pagination}
          sorting={page.sorting}
          onPaginationChange={page.setPagination}
          onSortingChange={page.setSorting}
          pageSizeOptions={PAGE_SIZES}
          status={page.status}
          onRetry={page.retry}
          emptyLabel={
            page.hasFilters ? t('users.emptyFiltered') : t('users.empty')
          }
          emptyAction={
            page.hasFilters ? (
              <Button
                type="button"
                variant="outline"
                onClick={page.clearFilters}
              >
                {t('table.clearFilters')}
              </Button>
            ) : (
              createButton
            )
          }
        />
      </div>

      {dialog.kind === 'create' || dialog.kind === 'edit' ? (
        <UserFormDialog
          key={dialog.kind === 'edit' ? `edit:${dialog.userId}` : 'create'}
          mode={dialog}
          onClose={page.closeDialog}
        />
      ) : null}
      {dialog.kind === 'reset-password' ? (
        <ResetPasswordFormDialog
          key={dialog.person.id}
          person={dialog.person}
          onClose={page.closeDialog}
        />
      ) : null}
    </section>
  );
}
