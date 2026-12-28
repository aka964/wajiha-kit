import type { PageResponse } from '@/types/api/page';
import type {
  CreateUserRequest,
  UserResponse,
  UpdateUserRequest,
} from '@/types/api/users';
import type { UserSearch } from '../validations/search';

export type UserRow = UserResponse;

export type NewUserPayload = CreateUserRequest;
export type UserPayload = UpdateUserRequest;

/** What the list request needs, in UI terms (1-based page, `name.asc` sort). */
export type UserListParams = UserSearch;

export type UserListResponse = PageResponse<UserRow>;
