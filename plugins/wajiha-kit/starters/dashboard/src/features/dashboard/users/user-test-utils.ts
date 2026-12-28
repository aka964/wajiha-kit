import type { UserRow } from './types/types';

export function makeUser(overrides: Partial<UserRow> = {}): UserRow {
  return {
    id: 'user-1',
    username: 'sample.user',
    name: 'مستخدم تجريبي',
    role: 'viewer',
    isActive: true,
    createdAt: '2026-11-01T08:00:00Z',
    ...overrides,
  };
}
