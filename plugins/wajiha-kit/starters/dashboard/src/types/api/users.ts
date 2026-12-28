/** `role` is one of `ROLES` (src/constants/roles.ts). */
interface UserFields {
  /** max 150 chars */
  name: string;
  role: string;
}

export interface CreateUserRequest extends UserFields {
  /** max 100 chars, unique, cannot be changed later */
  username: string;
  /** 10 to 128 chars */
  password: string;
}

export interface UpdateUserRequest extends UserFields {
  isActive: boolean;
}

export interface ResetPasswordRequest {
  /** 10 to 128 chars */
  newPassword: string;
}

export interface UserResponse extends UserFields {
  /** uuid */
  id: string;
  username: string;
  isActive: boolean;
  /** date-time */
  createdAt: string;
}
