import { create as createAxios, isAxiosError } from 'axios';
import { publicEnv } from '@/shared/env/public-env';
import { useAuthStore } from '../store/auth-store';
import { renewSession } from '../store/session';
import type { RefreshResponse } from '../types/api';
import { endpoints } from './endpoints';

/** renewed: send the request again. over: the session ended. unreachable: the server could not say. */
export type Renewal = 'renewed' | 'over' | 'unreachable';

const REFRESH_TIMEOUT_MS = 15_000;

// Its own client: no interceptors, so a refused refresh cannot ask for a refresh.
const refreshApi = createAxios({
  baseURL: publicEnv.VITE_ADMIN_API_URL,
  timeout: REFRESH_TIMEOUT_MS,
});

let running: Promise<Renewal> | null = null;
/** The last token that was replaced, and by which: a request sent with it may use the new one. */
let last: { from: string; to: string } | null = null;

async function refresh(accessToken: string, refreshToken: string | null): Promise<Renewal> {
  const useCookie = publicEnv.VITE_ADMIN_AUTH_REFRESH === 'cookie';
  if (!useCookie && refreshToken === null) {
    return 'over';
  }
  try {
    const { data } = await refreshApi.post<RefreshResponse>(
      endpoints.auth.refresh,
      useCookie ? {} : { refreshToken },
      { withCredentials: useCookie },
    );
    if (useAuthStore.getState().accessToken !== accessToken) {
      // The user signed out, or in again, while this was on its way.
      return 'over';
    }
    renewSession(data);
    last = { from: accessToken, to: data.accessToken };
    return 'renewed';
  } catch (error) {
    const status = isAxiosError(error) ? error.response?.status : undefined;
    return status === undefined || status >= 500 ? 'unreachable' : 'over';
  }
}

/**
 * Gets a new access token after a 401 to a request that carried `sent`. A refresh token works once, so all the
 * requests that fail together share one refresh, and one that fails a moment later finds it already done.
 */
export function renewAccess(sent: string): Promise<Renewal> {
  const { accessToken, refreshToken } = useAuthStore.getState();
  if (accessToken === null || sent === '') {
    return Promise.resolve('over');
  }
  if (sent !== accessToken) {
    const isReplaced = last !== null && last.from === sent && last.to === accessToken;
    return Promise.resolve(isReplaced ? 'renewed' : 'over');
  }
  running ??= refresh(accessToken, refreshToken).finally(() => {
    running = null;
  });
  return running;
}
