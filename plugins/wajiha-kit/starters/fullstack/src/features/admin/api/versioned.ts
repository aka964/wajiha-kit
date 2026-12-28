import type { AxiosRequestConfig, AxiosResponse } from 'axios';

/** A record with the version it was read at (the ETag header), to send back when saving it. */
export type Versioned<T> = T & { etag: string | null };

export function withVersion<T extends object>(response: AxiosResponse<T>): Versioned<T> {
  const etag: unknown = response.headers['etag'];
  return { ...response.data, etag: typeof etag === 'string' ? etag : null };
}

/** With `If-Match`, a record someone else changed meanwhile is refused (412) instead of overwritten. */
export function ifMatch(etag: string | null): Pick<AxiosRequestConfig, 'headers'> {
  return etag === null ? {} : { headers: { 'If-Match': etag } };
}
