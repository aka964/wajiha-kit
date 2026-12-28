import { describe, expect, it } from 'vitest';
import { toUserListParams } from '../utils/list-params';
import { defaultUserSearch } from '../validations/search';
import { toUserListQuery } from './users.service';

describe('toUserListQuery', () => {
  it('sends the page and page size and leaves default filters out', () => {
    expect(toUserListQuery(toUserListParams(defaultUserSearch))).toEqual({
      page: 1,
      pageSize: 10,
    });
  });

  it('maps sort and every filter to the backend names', () => {
    expect(
      toUserListQuery({
        page: 2,
        pageSize: 50,
        sort: 'username.desc',
        q: 'sample',
        role: 'viewer',
        status: 'active',
      }),
    ).toEqual({
      page: 2,
      pageSize: 50,
      sort: 'username,desc',
      q: 'sample',
      role: 'viewer',
      isActive: true,
    });
  });
});
