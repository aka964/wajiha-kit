import {
  create as createAxios,
  isAxiosError,
  type AxiosError,
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from 'axios';
import { publicEnv } from '@/shared/env/public-env';
import { toast } from '@/shared/store/toast-store';
import { useAuthStore } from '../store/auth-store';
import { endSession } from '../store/session';
import { apiErrorMessage, isCancelled } from './errors';
import { renewAccess } from './renew-access';
import { emitSessionExpired } from './session-events';

declare module 'axios' {
  interface AxiosRequestConfig {
    /** i18n key shown as a success toast after a create, update or delete. */
    successMessage?: string;
    /** No error toast: the caller shows the error itself (for example inside a form). */
    silentError?: boolean;
    /** Set by the client on the second try after a refresh, so there is never a third. */
    isSecondTry?: boolean;
  }
}

const REQUEST_TIMEOUT_MS = 20_000;

/** The page language (<html lang>), sent so the backend answers in it. */
function pageLanguage(): string {
  return typeof document === 'undefined' ? 'ar' : document.documentElement.lang || 'ar';
}

function prepare(config: InternalAxiosRequestConfig): InternalAxiosRequestConfig {
  config.headers['Accept-Language'] = pageLanguage();
  config.headers.Accept = 'application/json';
  return config;
}

function onSuccess(response: AxiosResponse): AxiosResponse {
  const method = response.config.method?.toLowerCase() ?? 'get';
  const { successMessage } = response.config;
  if (method !== 'get' && successMessage !== undefined) {
    toast.success({ key: successMessage });
  }
  return response;
}

function onError(error: unknown): never {
  if (!isCancelled(error) && !(isAxiosError(error) && error.config?.silentError === true)) {
    toast.error(apiErrorMessage(error));
  }
  throw error;
}

function create() {
  return createAxios({
    baseURL: publicEnv.VITE_ADMIN_API_URL,
    timeout: REQUEST_TIMEOUT_MS,
    headers: { 'Content-Type': 'application/json' },
  });
}

/** Requests that need no session (login). */
export const publicApi = create();
publicApi.interceptors.request.use(prepare);
publicApi.interceptors.response.use(onSuccess, onError);

/** Requests that carry the refresh cookie, when the API keeps the refresh token there. */
export const usesRefreshCookie = publicEnv.VITE_ADMIN_AUTH_REFRESH === 'cookie';

/**
 * Requests made by a signed-in user: the bearer token is added. A 401 asks for a new token once and sends the
 * request again; when there is none to have, the session ends.
 */
export const privateApi = create();
privateApi.interceptors.request.use((config) => {
  prepare(config);
  const token = useAuthStore.getState().accessToken;
  if (token !== null) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});
privateApi.interceptors.response.use(onSuccess, async (error: AxiosError) => {
  const { config } = error;
  if (error.response?.status !== 401 || config === undefined) {
    return onError(error);
  }
  const sent = String(config.headers.Authorization ?? '').replace(/^Bearer /, '');
  if (config.isSecondTry !== true) {
    const renewal = await renewAccess(sent);
    if (renewal === 'renewed') {
      config.headers.delete('Authorization');
      return privateApi.request({ ...config, isSecondTry: true });
    }
    if (renewal === 'unreachable') {
      // Nobody said the session is over: keep it, and let the user try again.
      return onError(error);
    }
  }
  // Only the request that carried the CURRENT session ends it. A late 401 for a request sent before
  // a sign-out (or before a newer sign-in) is a consequence, not a new expiry: no second redirect.
  if (sent !== '' && sent === useAuthStore.getState().accessToken) {
    endSession();
    emitSessionExpired();
  }
  throw error;
});
