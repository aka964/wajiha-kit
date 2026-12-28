import { fetchSuppliers } from '../suppliers/suppliers.service';
import type { Overview } from '../types/api';

const RECENT = 5;

/** The suppliers list already knows every number here (newest first, with a total): no endpoint of its own. */
export async function fetchOverview(): Promise<Overview> {
  const [all, active] = await Promise.all([
    fetchSuppliers({ page: 1, pageSize: RECENT }),
    fetchSuppliers({ page: 1, pageSize: 1, isActive: true }),
  ]);
  return {
    suppliers: {
      total: all.total,
      active: active.total,
      // Two answers, a moment apart: never below zero.
      inactive: Math.max(0, all.total - active.total),
    },
    recentlyUpdated: all.items,
  };
}
