/**
 * Every admin API path, relative to VITE_ADMIN_API_URL. The mock API (../mocks) answers the same paths.
 * Ids go in already encoded (encodeURIComponent in the service), so the mock can pass ':id' patterns.
 */
export const endpoints = {
  auth: {
    login: '/auth/login',
    logout: '/auth/logout',
    refresh: '/auth/refresh',
    changePassword: '/auth/change-password',
  },
  me: '/me',
  suppliers: {
    list: '/suppliers',
    create: '/suppliers',
    detail: (id: string) => `/suppliers/${id}`,
    update: (id: string) => `/suppliers/${id}`,
    remove: (id: string) => `/suppliers/${id}`,
  },
  users: {
    list: '/users',
    create: '/users',
    detail: (id: string) => `/users/${id}`,
    update: (id: string) => `/users/${id}`,
    resetPassword: (id: string) => `/users/${id}/reset-password`,
  },
} as const;
