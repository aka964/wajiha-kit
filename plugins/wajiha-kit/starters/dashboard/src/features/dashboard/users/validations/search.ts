import { z } from 'zod';
import { ROLES } from '@/constants/roles';
import {
  looseText,
  pageSchema,
  pageSizeSchema,
  withFallback,
} from '@/lib/list-search';

/**
 * The URL is the state of the list: page, size, sort, search and filters.
 * Every field falls back and has a default, so a bad or partial shared link
 * still opens the list.
 */
export const userSearchSchema = z.object({
  page: pageSchema,
  pageSize: pageSizeSchema,
  sort: withFallback(looseText, '').default(''),
  q: withFallback(looseText, '').default(''),
  role: withFallback(z.enum(['all', ...ROLES]), 'all').default('all'),
  status: withFallback(z.enum(['all', 'active', 'inactive']), 'all').default(
    'all',
  ),
});

export type UserSearch = z.infer<typeof userSearchSchema>;

export const defaultUserSearch: UserSearch = userSearchSchema.parse({});
