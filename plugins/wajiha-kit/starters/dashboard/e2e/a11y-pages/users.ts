import type { A11yPage } from './types';

export const pages: A11yPage[] = [
  {
    name: 'users',
    path: '/users',
    guarded: true,
    mocks: (mockApi) => mockApi.backend(),
  },
];
