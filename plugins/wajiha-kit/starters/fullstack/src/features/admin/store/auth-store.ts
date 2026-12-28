import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { usePermissionStore } from './permission-store';
import { SESSION_STORE_VERSION, sessionPersistStorage } from './session-storage';

export type AdminUser = { id: string; username: string; name: string };

type Tokens = { accessToken: string; refreshToken: string | null };

type AuthState = {
  user: AdminUser | null;
  accessToken: string | null;
  /** Good for one refresh. Null when the backend has none, or keeps it in a cookie. */
  refreshToken: string | null;
  setSession: (session: { user: AdminUser } & Tokens) => void;
  setTokens: (tokens: Tokens) => void;
  setUser: (user: AdminUser) => void;
  clear: () => void;
};

/**
 * The admin session. sessionStorage, not localStorage: closing the tab signs out, and nothing outlives the
 * browser session. With VITE_ADMIN_AUTH_REFRESH=cookie the refresh token is not here at all.
 */
export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      user: null,
      accessToken: null,
      refreshToken: null,
      setSession: ({ user, accessToken, refreshToken }) => {
        set({ user, accessToken, refreshToken });
      },
      setTokens: ({ accessToken, refreshToken }) => {
        set({ accessToken, refreshToken });
      },
      setUser: (user) => {
        set({ user });
      },
      clear: () => {
        set({ user: null, accessToken: null, refreshToken: null });
        usePermissionStore.getState().clear();
      },
    }),
    { name: 'admin-auth', version: SESSION_STORE_VERSION, storage: sessionPersistStorage() },
  ),
);

export function isSignedIn(): boolean {
  const { user, accessToken } = useAuthStore.getState();
  return user !== null && accessToken !== null;
}
