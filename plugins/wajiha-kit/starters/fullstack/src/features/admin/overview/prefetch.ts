import { PERMS } from '../constants/permissions';
import { getAdminQueryClient } from '../lib/query-client';
import { hasPermission } from '../store/permission-store';
import { overviewQueryOptions } from './use-overview';

/** The overview route's loader: starts the numbers' request, awaits nothing (see suppliers/prefetch.ts). */
export function prefetchOverview(): void {
  if (!hasPermission(PERMS.supplier.read)) {
    return;
  }
  void getAdminQueryClient().prefetchQuery(overviewQueryOptions());
}
