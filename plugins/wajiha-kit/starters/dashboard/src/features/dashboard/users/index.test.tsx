import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { PERMS, type Permission } from '@/constants/permissions';
import { authHandlers } from '@/mocks/handlers/auth';
import { userHandlers } from '@/mocks/handlers/users';
import { resetMockDb } from '@/mocks/seed/base';
import { users } from '@/mocks/seed/users';
import { signIn } from '@/test/fixtures/auth';
import { tt } from '@/test/i18n';
import { server } from '@/test/msw/server';
import { screen, waitFor, within } from '@/test/render';
import { renderApp } from '@/test/render-app';
import type { UserRow } from './types/types';

const ALL: Permission[] = Object.values(PERMS.user);
const WAIT = { timeout: 5000 };

interface Sent {
  line: string;
  body: unknown;
}

/** Every request about users the page sends. */
let sent: Sent[] = [];
async function onRequest({ request }: { request: Request }) {
  const url = new URL(request.url);
  if (url.pathname.startsWith('/api/users')) {
    const entry: Sent = {
      line: `${request.method} ${url.pathname}${decodeURIComponent(url.search)}`,
      body: null,
    };
    sent.push(entry);
    if (request.method !== 'GET') {
      entry.body = await request.clone().json();
    }
  }
}

function sentBy(method: string) {
  return sent.filter((entry) => entry.line.startsWith(method));
}

function seeded(username: string): UserRow {
  const person = users.find((row) => row.username === username);
  if (!person) {
    throw new Error(`no seeded person ${username}`);
  }
  return person;
}

async function open(url: string, permissions = ALL) {
  signIn({ roles: [], permissions });
  const view = await renderApp(url);
  await screen.findByRole(
    'heading',
    { level: 1, name: tt('users.title') },
    WAIT,
  );
  return view;
}

/** Looks again each time: the cells are drawn anew once it is known who is signed in. */
async function seeText(text: string) {
  await waitFor(() => {
    expect(screen.getByText(text)).toBeVisible();
  }, WAIT);
}

const starting = (label: string) => new RegExp(`^${label}( \\*)?$`);

beforeEach(() => {
  resetMockDb();
  sent = [];
  server.use(...authHandlers, ...userHandlers);
  server.events.on('request:start', onRequest);
});

afterEach(() => {
  server.events.removeListener('request:start', onRequest);
});

describe('users page', () => {
  it('filters from a shared link and clears the filters', async () => {
    const { user, router } = await open('/users?role=viewer&status=inactive');
    await seeText('viewer.12');
    expect(sent[0]?.line).toBe(
      'GET /api/users?page=1&pageSize=10&role=viewer&isActive=false',
    );
    expect(screen.queryByText('viewer.1')).toBeNull();
    await user.click(
      screen.getByRole('button', { name: tt('table.clearFilters') }),
    );
    await seeText('viewer.1');
    expect(router.state.location.search).toEqual({});
  });

  it('shows a taken username under its field, then adds the person', async () => {
    const { user } = await open('/users');
    await user.click(
      await screen.findByRole('button', { name: tt('users.create') }, WAIT),
    );
    const dialog = await screen.findByRole('dialog');
    const field = (key: string) =>
      within(dialog).getByLabelText(starting(tt(key)));
    await within(dialog).findByLabelText(
      starting(tt('users.fields.name')),
      {},
      WAIT,
    );
    const pick = async (label: string, option: string) => {
      await user.click(
        within(dialog).getByRole('combobox', { name: starting(label) }),
      );
      await user.click(await screen.findByRole('option', { name: option }));
    };
    await user.type(field('users.fields.name'), 'Sample person');
    await user.type(field('users.fields.username'), 'admin');
    await user.type(field('users.fields.password'), 'sample-pass-1');
    await pick(tt('users.fields.role'), tt('shell.roles.viewer'));
    const save = within(dialog).getByRole('button', {
      name: tt('common.save'),
    });
    await user.click(save);
    expect(
      await within(dialog).findByText(
        /This username is already in use|اسم المستخدم مستخدم مسبقاً/,
        {},
        WAIT,
      ),
    ).toBeVisible();

    await user.type(field('users.fields.username'), '2');
    await pick(tt('users.fields.role'), tt('shell.roles.admin'));
    await user.click(save);
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    }, WAIT);
    expect(sentBy('POST').at(-1)?.body).toEqual({
      username: 'admin2',
      password: 'sample-pass-1',
      name: 'Sample person',
      role: 'admin',
    });
  });

  it('stops a person', async () => {
    const { user } = await open('/users?q=viewer.3');
    await user.click(
      await screen.findByRole('button', { name: /^Edit / }, WAIT),
    );
    const dialog = await screen.findByRole('dialog');
    await user.click(await within(dialog).findByRole('switch', {}, WAIT));
    await user.click(
      within(dialog).getByRole('button', { name: tt('common.save') }),
    );
    await waitFor(() => {
      expect(seeded('viewer.3').isActive).toBe(false);
    }, WAIT);
    expect(sentBy('PUT')[0]?.body).toMatchObject({
      role: 'viewer',
      isActive: false,
    });
  });

  it('opens only the name of one’s own account', async () => {
    const { user } = await open('/users?role=admin');
    await user.click(
      await screen.findByRole('button', { name: /^Edit / }, WAIT),
    );
    const dialog = await screen.findByRole('dialog');
    const name = await within(dialog).findByLabelText(
      starting(tt('users.fields.name')),
      {},
      WAIT,
    );
    expect(
      within(dialog).getByText(tt('users.dialog.ownDescription')),
    ).toBeVisible();
    expect(within(dialog).queryByRole('combobox')).toBeNull();
    expect(within(dialog).queryByRole('switch')).toBeNull();
    await user.type(name, ' 2');
    await user.click(
      within(dialog).getByRole('button', { name: tt('common.save') }),
    );
    await waitFor(() => {
      expect(seeded('admin').name).toBe('مدير النظام 2');
    }, WAIT);
  });

  it('resets a password once it is long enough', async () => {
    const { user } = await open('/users?q=viewer.3');
    await user.click(
      await screen.findByRole('button', { name: /^Reset the password/ }, WAIT),
    );
    const dialog = await screen.findByRole('dialog');
    const password = within(dialog).getByLabelText(
      starting(tt('users.fields.newPassword')),
    );
    const submit = within(dialog).getByRole('button', {
      name: tt('users.password.submit'),
    });
    await user.type(password, 'short');
    await user.click(submit);
    expect(
      await within(dialog).findByText(tt('users.validation.passwordLength')),
    ).toBeVisible();
    expect(sentBy('POST')).toHaveLength(0);

    await user.type(password, '-but-longer');
    await user.click(submit);
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    }, WAIT);
    expect(sentBy('POST')[0]).toEqual({
      line: `POST /api/users/${seeded('viewer.3').id}/reset-password`,
      body: { newPassword: 'short-but-longer' },
    });
  });

  it('gives a reader no actions', async () => {
    await open('/users', [PERMS.user.view]);
    await seeText('viewer.3');
    expect(screen.queryByRole('button', { name: /^Edit / })).toBeNull();
    expect(
      screen.queryByRole('button', { name: tt('users.create') }),
    ).toBeNull();
  });
});
