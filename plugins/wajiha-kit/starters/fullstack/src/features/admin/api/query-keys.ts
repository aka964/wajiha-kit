/** TanStack Query keys, one factory per resource, so invalidation always names the same arrays. */
export const qk = {
  me: ['me'] as const,
  overview: ['overview'] as const,
  suppliers: {
    all: ['suppliers'] as const,
    list: (params: object) => ['suppliers', 'list', params] as const,
    detail: (id: string) => ['suppliers', 'detail', id] as const,
  },
  users: {
    all: ['users'] as const,
    list: (params: object) => ['users', 'list', params] as const,
    detail: (id: string) => ['users', 'detail', id] as const,
  },
};
