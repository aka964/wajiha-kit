import { describe, expect, it } from 'vitest';
import { userSearchSchema } from './search';

describe('userSearchSchema', () => {
  it('has a default for every field', () => {
    expect(userSearchSchema.parse({})).toEqual({
      page: 1,
      pageSize: 10,
      sort: '',
      q: '',
      role: 'all',
      status: 'all',
    });
  });

  it('keeps good values and replaces bad ones', () => {
    expect(
      userSearchSchema.parse({ role: 'viewer', status: 'other', page: 'x' }),
    ).toMatchObject({ role: 'viewer', status: 'all', page: 1 });
    expect(userSearchSchema.parse({ role: 'other' }).role).toBe('all');
  });
});
