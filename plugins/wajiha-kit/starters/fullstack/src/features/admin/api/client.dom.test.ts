import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import { publicEnv } from '@/shared/env/public-env';
import { useToastStore } from '@/shared/store/toast-store';
import { server } from '@/test/msw-server';
import { useAuthStore } from '../store/auth-store';
import { privateApi } from './client';
import { endpoints } from './endpoints';
import { onSessionExpired } from './session-events';

const api = (path: string) => `${publicEnv.VITE_ADMIN_API_URL}${path}`;

function signIn(refreshToken: string | null = null): void {
  useAuthStore.getState().setSession({
    user: { id: 'u1', username: 'demo', name: 'Demo' },
    accessToken: 'mock-token-admin-test',
    refreshToken,
  });
}

describe('admin API client', () => {
  it('sends the bearer token and the page language', async () => {
    signIn();
    document.documentElement.lang = 'en';
    let seen: { auth: string | null; lang: string | null } = { auth: null, lang: null };
    server.use(
      http.get(api(endpoints.suppliers.list), ({ request }) => {
        seen = {
          auth: request.headers.get('Authorization'),
          lang: request.headers.get('Accept-Language'),
        };
        return HttpResponse.json({});
      }),
    );
    await privateApi.get(endpoints.suppliers.list);
    expect(seen).toEqual({ auth: 'Bearer mock-token-admin-test', lang: 'en' });
  });

  it('ends the session on a 401 and tells the layout', async () => {
    signIn();
    let expired = false;
    const stop = onSessionExpired(() => {
      expired = true;
    });
    server.use(
      http.get(api(endpoints.suppliers.list), () => HttpResponse.json({}, { status: 401 })),
    );
    await expect(privateApi.get(endpoints.suppliers.list)).rejects.toThrow();
    stop();
    expect(expired).toBe(true);
    expect(useAuthStore.getState().accessToken).toBeNull();
  });

  it('gets a new token on a 401 and sends the request again', async () => {
    signIn('mock-refresh-admin-1');
    const sent: Array<string | null> = [];
    let refreshes = 0;
    server.use(
      http.post(api(endpoints.auth.refresh), async ({ request }) => {
        refreshes += 1;
        expect(await request.json()).toEqual({ refreshToken: 'mock-refresh-admin-1' });
        return HttpResponse.json({ accessToken: 'next', refreshToken: 'mock-refresh-admin-2' });
      }),
      http.put(api('/thing'), async ({ request }) => {
        const token = request.headers.get('Authorization');
        sent.push(token);
        return token === 'Bearer next'
          ? HttpResponse.json(await request.json())
          : HttpResponse.json({}, { status: 401 });
      }),
    );
    // Together: a refresh token works once, so they must share one refresh.
    const answers = await Promise.all([
      privateApi.put('/thing', { a: 1 }),
      privateApi.put('/thing', { a: 2 }),
    ]);
    expect(answers.map((answer) => answer.data as unknown)).toEqual([{ a: 1 }, { a: 2 }]);
    expect(refreshes).toBe(1);
    expect(sent).toHaveLength(4);
    expect(useAuthStore.getState()).toMatchObject({
      accessToken: 'next',
      refreshToken: 'mock-refresh-admin-2',
    });
  });

  it('ends the session when the refresh is refused, or when the new token is refused too', async () => {
    let expired = 0;
    const stop = onSessionExpired(() => {
      expired += 1;
    });
    server.use(http.get(api('/thing'), () => HttpResponse.json({}, { status: 401 })));

    signIn('mock-refresh-expired-1');
    await expect(privateApi.get('/thing')).rejects.toThrow();
    expect(useAuthStore.getState().accessToken).toBeNull();

    signIn('mock-refresh-admin-1');
    await expect(privateApi.get('/thing')).rejects.toThrow();
    expect(useAuthStore.getState().accessToken).toBeNull();
    stop();
    expect(expired).toBe(2);
  });

  it('keeps the session when the server cannot answer the refresh', async () => {
    signIn('mock-refresh-admin-1');
    server.use(
      http.get(api('/thing'), () => HttpResponse.json({}, { status: 401 })),
      http.post(api(endpoints.auth.refresh), () => HttpResponse.json({}, { status: 503 })),
    );
    await expect(privateApi.get('/thing')).rejects.toThrow();
    expect(useAuthStore.getState().refreshToken).toBe('mock-refresh-admin-1');
  });

  it('does not bring back a session the user left while the refresh was running', async () => {
    signIn('mock-refresh-admin-1');
    server.use(
      http.get(api('/thing'), () => HttpResponse.json({}, { status: 401 })),
      http.post(api(endpoints.auth.refresh), () => {
        useAuthStore.getState().clear();
        return HttpResponse.json({ accessToken: 'next', refreshToken: 'next' });
      }),
    );
    await expect(privateApi.get('/thing')).rejects.toThrow();
    expect(useAuthStore.getState().accessToken).toBeNull();
  });

  it('ignores a late 401 for a request sent with an older session', async () => {
    signIn();
    let expired = 0;
    const stop = onSessionExpired(() => {
      expired += 1;
    });
    server.use(
      http.get(api(endpoints.suppliers.list), () => HttpResponse.json({}, { status: 401 })),
    );
    const pending = privateApi.get(endpoints.suppliers.list);
    // The user signs out (or in again) before the answer arrives.
    useAuthStore.getState().clear();
    await expect(pending).rejects.toThrow();
    stop();
    expect(expired).toBe(0);
  });

  it('sends the token it was given for a request made while signing out', async () => {
    signIn();
    let auth: string | null = null;
    server.use(
      http.post(api(endpoints.auth.logout), ({ request }) => {
        auth = request.headers.get('Authorization');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const pending = privateApi.post(endpoints.auth.logout, null, {
      silentError: true,
      headers: { Authorization: 'Bearer mock-token-admin-test' },
    });
    useAuthStore.getState().clear();
    await pending;
    expect(auth).toBe('Bearer mock-token-admin-test');
  });

  it('shows the backend message for a failed request, and a success message for a change', async () => {
    signIn();
    server.use(
      http.get(api(endpoints.suppliers.list), () =>
        HttpResponse.json({ message: 'Server is busy' }, { status: 503 }),
      ),
    );
    await expect(privateApi.get(endpoints.suppliers.list)).rejects.toThrow();
    await privateApi.put(endpoints.me, { displayName: 'A' }, { successMessage: 'settings.saved' });
    expect(useToastStore.getState().toasts.map((toast) => toast.message)).toEqual([
      { text: 'Server is busy' },
      { key: 'settings.saved' },
    ]);
  });

  it('stays quiet when the caller handles the error itself', async () => {
    signIn();
    server.use(
      http.get(api(endpoints.suppliers.list), () => HttpResponse.json({}, { status: 500 })),
    );
    await expect(privateApi.get(endpoints.suppliers.list, { silentError: true })).rejects.toThrow();
    expect(useToastStore.getState().toasts).toEqual([]);
  });
});
