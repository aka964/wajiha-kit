import { createRoute, type AnyRoute } from '@tanstack/react-router';
import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import { publicEnv } from '@/shared/env/public-env';
import { useToastStore } from '@/shared/store/toast-store';
import { tt } from '@/test/i18n';
import { server } from '@/test/msw-server';
import { screen, waitFor } from '@/test/render';
import { renderRoutes } from '@/test/render-router';
import { useAuthStore } from '../store/auth-store';
import { startSession } from '../store/session';
import { SettingsPage } from './index';

function settingsRoutes(root: AnyRoute) {
  const settings = createRoute({
    getParentRoute: () => root,
    path: '/$locale/admin',
    component: SettingsPage,
  });
  const login = createRoute({
    getParentRoute: () => root,
    path: '/$locale/admin/login',
    component: () => <p>login page</p>,
  });
  return [settings, login];
}

const renderSettings = () => renderRoutes(settingsRoutes, { url: '/en/admin' });

function signIn(name = 'Demo Admin') {
  startSession({
    accessToken: 'mock-token-admin-abc',
    user: { id: 'u1', username: 'demo', name },
    roles: ['admin'],
    permissions: [],
  });
}

const nameField = () => screen.findByLabelText(new RegExp(`^${tt('settings.name')}`, 'u'));

describe('<SettingsPage>', () => {
  it('loads the profile into the form', async () => {
    signIn();
    await renderSettings();
    expect(await nameField()).toHaveValue('Demo Admin');
  });

  it('shows an error with a retry when the profile cannot be loaded', async () => {
    signIn();
    server.use(
      http.get(`${publicEnv.VITE_ADMIN_API_URL}/me`, () =>
        HttpResponse.json({ message: 'boom' }, { status: 500 }),
      ),
    );
    const { user } = await renderSettings();
    expect(await screen.findByText(tt('settings.loadError'))).toBeInTheDocument();
    server.resetHandlers();
    await user.click(screen.getByRole('button', { name: tt('ui.tryAgain') }));
    expect(await nameField()).toHaveValue('Demo Admin');
  });

  it('saves the profile, toasts, and updates the name kept for the top bar', async () => {
    signIn();
    const { user } = await renderSettings();
    const field = await nameField();
    await user.clear(field);
    await user.type(field, 'Sara Ahmed');
    await user.click(screen.getByRole('button', { name: tt('ui.save') }));
    await waitFor(() => {
      expect(useAuthStore.getState().user?.name).toBe('Sara Ahmed');
    });
    expect(useToastStore.getState().toasts).toEqual([
      expect.objectContaining({ tone: 'success', message: { key: 'settings.saved' } }),
    ]);
  });

  it('asks for the name before it sends anything', async () => {
    signIn();
    const { user } = await renderSettings();
    const field = await nameField();
    await user.clear(field);
    await user.click(screen.getByRole('button', { name: tt('ui.save') }));
    expect(await screen.findByText(tt('settings.nameRequired'))).toBeInTheDocument();
    expect(useAuthStore.getState().user?.name).toBe('Demo Admin');
  });

  it('changes the password and leaves the session, which the backend has ended', async () => {
    signIn();
    const { user, router } = await renderRoutes(settingsRoutes, { url: '/en/admin' });
    const field = (key: string) => screen.findByLabelText(new RegExp(`^${tt(key)}`, 'u'));
    await user.type(await field('settings.currentPassword'), 'wrong');
    await user.type(await field('settings.newPassword'), 'long-enough-1');
    await user.type(await field('settings.repeatPassword'), 'long-enough-1');
    const button = screen.getByRole('button', { name: tt('settings.changePassword') });
    await user.click(button);
    await waitFor(async () => {
      expect(await field('settings.currentPassword')).toHaveAttribute('aria-invalid', 'true');
    });
    expect(useAuthStore.getState().accessToken).not.toBeNull();

    await user.clear(await field('settings.currentPassword'));
    await user.type(await field('settings.currentPassword'), 'right');
    await user.click(button);
    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/en/admin/login');
    });
    expect(useAuthStore.getState().accessToken).toBeNull();
  });
});
