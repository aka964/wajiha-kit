// The admin's API contract: what the backend sends and accepts. The mock API (../mocks) implements it.

export type LoginRequest = { username: string; password: string };

/** What a refresh answers. `refreshToken` is left out when it travels in an HttpOnly cookie, or when there is none. */
export type RefreshResponse = { accessToken: string; refreshToken?: string };

export type LoginResponse = RefreshResponse & {
  user: { id: string; username: string; name: string };
  roles: string[];
  permissions: string[];
};

/** GET and PUT /me. Only the name is the user's own to change. */
export type Me = { userId: string; username: string; displayName: string };

export type RenameMeRequest = { displayName: string };

export type ChangePasswordRequest = { currentPassword: string; newPassword: string };

export type User = {
  id: string;
  username: string;
  name: string;
  role: string;
  isActive: boolean;
  /** ISO date-time */
  createdAt: string;
};

export type CreateUserRequest = { username: string; name: string; role: string; password: string };

export type UpdateUserRequest = { name: string; role: string; isActive: boolean };

/** Query string of GET /users. `page` starts at 1. */
export type UserListParams = {
  q?: string;
  role?: string;
  isActive?: boolean;
  page: number;
  pageSize: number;
};

export type Supplier = {
  id: string;
  code: string;
  name: string;
  contactName: string | null;
  phone: string | null;
  email: string | null;
  notes: string | null;
  isActive: boolean;
  /** ISO date-time */
  updatedAt: string;
};

export type SupplierRequest = {
  code: string;
  name: string;
  contactName?: string;
  phone?: string;
  email?: string;
  notes?: string;
  isActive: boolean;
};

/** Query string of GET /suppliers. `page` starts at 1. */
export type SupplierListParams = {
  q?: string;
  isActive?: boolean;
  page: number;
  pageSize: number;
};

export type Page<T> = { items: T[]; total: number; page: number; pageSize: number };

/** Put together from the suppliers list: see overview/overview.service.ts. */
export type Overview = {
  suppliers: { total: number; active: number; inactive: number };
  recentlyUpdated: Supplier[];
};
