import { useTranslation } from 'react-i18next';
import { SearchField } from '@/components/filters/search-field';
import { ListFilterSelect } from '@/components/table/list-filter-select';
import { Button } from '@/components/ui/button';
import { ROLES } from '@/constants/roles';
import { RefreshCw } from '@/lib/icons';
import {
  toRoleFilter,
  toUserStatusFilter,
  useUserFilters,
} from '../hooks/filter/use-user-filters';

export function UserFilterBar() {
  const { t } = useTranslation();
  const filters = useUserFilters();
  const { q, role, status } = filters.search;

  return (
    <search
      aria-label={t('users.filters.label')}
      className="gap-field flex flex-wrap items-center"
    >
      <SearchField
        value={q}
        onCommit={(next) => {
          filters.setFilters({ q: next });
        }}
        placeholder={t('users.filters.searchPlaceholder')}
      />
      <ListFilterSelect
        id="filter-role"
        label={t('users.fields.role')}
        value={role === 'all' ? '' : role}
        options={ROLES.map((value) => ({
          value,
          label: t(`shell.roles.${value}`),
        }))}
        onChange={(next) => {
          filters.setFilters({ role: toRoleFilter(next) });
        }}
      />
      <ListFilterSelect
        id="filter-status"
        label={t('users.fields.status')}
        value={status === 'all' ? '' : status}
        options={[
          { value: 'active', label: t('common.active') },
          { value: 'inactive', label: t('common.inactive') },
        ]}
        onChange={(next) => {
          filters.setFilters({ status: toUserStatusFilter(next) });
        }}
      />
      {filters.hasFilters ? (
        <Button
          type="button"
          variant="ghost"
          className="text-text-secondary h-10 gap-2 px-2"
          onClick={filters.clear}
        >
          <RefreshCw className="size-4" />
          {t('table.clearFilters')}
        </Button>
      ) : null}
    </search>
  );
}
