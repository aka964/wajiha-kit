export interface LoginPayload {
  username: string;
  password: string;
}

/**
 * The sign-in answer every kit foundation reads (the fullstack admin reads the same names):
 * `{ accessToken, refreshToken?, user?, tenantId?, roles?, permissions? }`. The token names are those of
 * ASP.NET Core Identity's bearer token response; `expiresIn` and `tokenType` may come too and are ignored.
 */
export interface LoginResponse {
  accessToken: string;
  /** Absent when the backend keeps the refresh token in an HttpOnly cookie. */
  refreshToken?: string;
  /** Optional: when absent, the id is read from the access token (`sub`). */
  user?: { id: string; username?: string; name?: string };
  /** Optional: when absent, read from the access token (`tenant_id`). */
  tenantId?: string;
  /** Optional: when absent, read from the access token (`roles`). */
  roles?: string[];
  permissions?: string[];
}

export interface RefreshResponse {
  accessToken: string;
  /** Absent when the backend keeps the refresh token in an HttpOnly cookie. */
  refreshToken?: string;
}

export interface ChangePasswordPayload {
  current_password: string;
  new_password: string;
}

export interface AccessTokenPayload {
  token_type?: string;
  exp?: number;
  iat?: number;
  jti?: string;
  sub?: string;
  tenant_id?: string;
  roles?: string[];
  permissions?: string[];
  scopes?: Record<string, string>;
}
