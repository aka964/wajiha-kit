import type { UserResponse } from '@/types/api/users';
import { isoDaysAgo, seedTable } from './base';
import { ME_USER_ID, userId } from './people';

/** 13 accounts: the signed-in administrator, then viewers of whom one cannot sign in. */
export const users: UserResponse[] = seedTable(() => [
  {
    id: ME_USER_ID,
    username: 'admin',
    name: 'مدير النظام',
    role: 'admin',
    isActive: true,
    createdAt: isoDaysAgo(300),
  },
  ...Array.from(
    { length: 12 },
    (_, i): UserResponse => ({
      id: userId(i + 1),
      username: `viewer.${i + 1}`,
      name: `مستخدم تجريبي ${i + 1}`,
      role: 'viewer',
      isActive: i !== 11,
      createdAt: isoDaysAgo(200 - i),
    }),
  ),
]);
