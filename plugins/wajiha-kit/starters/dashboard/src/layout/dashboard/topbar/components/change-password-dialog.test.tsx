import { HttpResponse, http } from 'msw';
import { describe, expect, it, vi } from 'vitest';
import { endpoints } from '@/constants/api';
import { signIn } from '@/test/fixtures/auth';
import { tt } from '@/test/i18n';
import { authApi } from '@/test/msw/handlers';
import { server } from '@/test/msw/server';
import { renderWithRouter, screen, waitFor } from '@/test/render';
import { ChangePasswordDialog } from './change-password-dialog';

const field = (key: string) =>
  screen.getByLabelText(new RegExp(`^${tt(key)}( \\*)?$`));

describe('ChangePasswordDialog', () => {
  it('sends nothing until the new password is typed twice, then closes', async () => {
    signIn();
    const bodies: unknown[] = [];
    server.use(
      http.post(authApi(endpoints.auth.changePassword), async ({ request }) => {
        bodies.push(await request.json());
        return new HttpResponse(null, { status: 204 });
      }),
      http.post(
        authApi(endpoints.auth.logout),
        () => new HttpResponse(null, { status: 204 }),
      ),
    );
    const onClose = vi.fn();
    const { user } = await renderWithRouter(
      <ChangePasswordDialog onClose={onClose} />,
    );

    await user.type(field('changePassword.current'), 'old-password');
    await user.type(field('changePassword.new'), 'long-enough-1');
    await user.type(field('changePassword.repeat'), 'long-enough');
    const save = screen.getByRole('button', { name: tt('common.save') });
    await user.click(save);
    expect(
      await screen.findByText(tt('changePassword.validation.mismatch')),
    ).toBeVisible();
    expect(bodies).toEqual([]);

    await user.type(field('changePassword.repeat'), '-1');
    await user.click(save);
    await waitFor(() => {
      expect(onClose).toHaveBeenCalledOnce();
    });
    expect(bodies).toEqual([
      { currentPassword: 'old-password', newPassword: 'long-enough-1' },
    ]);
  });
});
