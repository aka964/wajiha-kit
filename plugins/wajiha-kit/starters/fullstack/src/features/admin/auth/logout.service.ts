import { publicApi, usesRefreshCookie } from '../api/client';
import { endpoints } from '../api/endpoints';

export type EndedSession = { accessToken: string | null; refreshToken: string | null };

/**
 * Tells the backend the session is over. The tokens are passed explicitly: the local session is already cleared
 * when the request is sent, and a backend can only end a session it can identify. Failing is fine (the local
 * session is gone either way), so it never throws and never toasts.
 */
export async function logout({ accessToken, refreshToken }: EndedSession): Promise<void> {
  try {
    await publicApi.post(endpoints.auth.logout, refreshToken === null ? null : { refreshToken }, {
      silentError: true,
      withCredentials: usesRefreshCookie,
      ...(accessToken === null ? {} : { headers: { Authorization: `Bearer ${accessToken}` } }),
    });
  } catch {
    // Nothing to do: see above.
  }
}
