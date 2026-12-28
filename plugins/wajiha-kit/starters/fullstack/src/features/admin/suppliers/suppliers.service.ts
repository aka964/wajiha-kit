import { privateApi } from '../api/client';
import { endpoints } from '../api/endpoints';
import { ifMatch, withVersion, type Versioned } from '../api/versioned';
import type { Page, Supplier, SupplierListParams, SupplierRequest } from '../types/api';

export async function fetchSuppliers(params: SupplierListParams): Promise<Page<Supplier>> {
  const { data } = await privateApi.get<Page<Supplier>>(endpoints.suppliers.list, {
    params: {
      q: params.q === undefined || params.q === '' ? undefined : params.q,
      isActive: params.isActive,
      page: params.page,
      pageSize: params.pageSize,
      // The latest change first.
      sort: 'updatedAt,desc',
    },
  });
  return data;
}

/** With its version: a save sends it back, so nobody overwrites what someone else changed meanwhile. */
export async function fetchSupplier(id: string): Promise<Versioned<Supplier>> {
  return withVersion(
    await privateApi.get<Supplier>(endpoints.suppliers.detail(encodeURIComponent(id))),
  );
}

export async function createSupplier(payload: SupplierRequest): Promise<Supplier> {
  const { data } = await privateApi.post<Supplier>(endpoints.suppliers.create, payload, {
    successMessage: 'suppliers.created',
    // The form shows the error (under the input it names, or a toast): see lib/apply-field-errors.ts.
    silentError: true,
  });
  return data;
}

export async function updateSupplier(
  id: string,
  payload: SupplierRequest,
  etag: string | null,
): Promise<Supplier> {
  const { data } = await privateApi.put<Supplier>(
    endpoints.suppliers.update(encodeURIComponent(id)),
    payload,
    { successMessage: 'suppliers.updated', silentError: true, ...ifMatch(etag) },
  );
  return data;
}

export async function deleteSupplier(id: string): Promise<void> {
  await privateApi.delete(endpoints.suppliers.remove(encodeURIComponent(id)), {
    successMessage: 'suppliers.deleted',
  });
}
