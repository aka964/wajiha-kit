import { useState } from 'react';
import { beforeEach, describe, expect, it } from 'vitest';
import { tt } from '@/test/i18n';
import { renderWithProviders, screen, waitFor, within } from '@/test/render';
import { PERMS } from '../constants/permissions';
import { db } from '../mocks/db';
import { startSession } from '../store/session';
import { UsersPage } from './index';
import { parseUsersSearch, type UsersSearch } from './user-search';

function signIn(permissions: string[], roles: string[] = []): void {
  startSession({
    user: { id: 'u1', username: 'demo', name: 'Demo' },
    accessToken: 'mock-token-admin-test',
    roles,
    permissions,
  });
}

const NO_SEARCH: UsersSearch = {};

function Harness({ initial = NO_SEARCH }: { initial?: UsersSearch }) {
  const [search, setSearch] = useState<UsersSearch>(initial);
  return <UsersPage search={search} onSearchChange={setSearch} />;
}

const label = (key: string): RegExp => new RegExp(`^${tt(key)}`, 'u');

async function rowOf(username: string): Promise<HTMLElement> {
  const table = await screen.findByRole('table');
  return (await within(table).findByText(username)).closest('tr') as HTMLElement;
}

describe('users page', () => {
  beforeEach(() => {
    document.documentElement.lang = 'en';
    return () => {
      document.documentElement.lang = '';
    };
  });

  it('adds a user, and says which input is wrong', async () => {
    signIn([], ['admin']);
    const { user } = renderWithProviders(<Harness />);
    await rowOf('admin');
    await user.click(screen.getByRole('button', { name: tt('users.create') }));
    const dialog = await screen.findByRole('dialog');
    const save = within(dialog).getByRole('button', { name: tt('ui.save') });
    await user.click(save);
    expect(await within(dialog).findByText(tt('users.usernameRequired'))).toBeInTheDocument();
    expect(within(dialog).getByText(tt('users.roleRequired'))).toBeInTheDocument();
    expect(within(dialog).getByText(tt('users.passwordLength'))).toBeInTheDocument();

    await user.type(within(dialog).getByLabelText(label('users.fieldName')), 'Sara');
    await user.type(within(dialog).getByLabelText(label('users.fieldUsername')), 'admin');
    await user.type(within(dialog).getByLabelText(label('users.fieldPassword')), 'long-enough-1');
    await user.click(within(dialog).getByRole('combobox'));
    await user.click(await screen.findByRole('option', { name: tt('users.roleViewer') }));
    await user.click(save);
    expect(await within(dialog).findByText('This user name is already used')).toBeInTheDocument();

    const username = within(dialog).getByLabelText(label('users.fieldUsername'));
    await user.clear(username);
    await user.type(username, 'sara');
    await user.click(save);
    expect(await rowOf('sara')).toHaveTextContent(tt('users.roleViewer'));
  });

  it('stops a user, and resets a password', async () => {
    signIn([], ['admin']);
    const { user } = renderWithProviders(<Harness />);
    await user.click(
      within(await rowOf('viewer.1')).getByRole('button', { name: tt('users.edit') }),
    );
    const dialog = await screen.findByRole('dialog');
    const save = within(dialog).getByRole('button', { name: tt('ui.save') });
    await waitFor(() => {
      expect(save).toBeEnabled();
    });
    await user.click(within(dialog).getByRole('switch'));
    await user.click(save);
    await waitFor(() => {
      expect(db.users.find((row) => row.username === 'viewer.1')?.isActive).toBe(false);
    });
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });

    await user.click(
      within(await rowOf('viewer.1')).getByRole('button', { name: tt('users.resetPassword') }),
    );
    const reset = await screen.findByRole('dialog');
    const password = within(reset).getByLabelText(label('users.fieldNewPassword'));
    await user.type(password, 'short');
    await user.click(within(reset).getByRole('button', { name: tt('ui.save') }));
    expect(await within(reset).findByText(tt('users.passwordLength'))).toBeInTheDocument();
    await user.type(password, '-but-longer');
    await user.click(within(reset).getByRole('button', { name: tt('ui.save') }));
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    });
  });

  it('leaves only the name open on your own account', async () => {
    signIn([], ['admin']);
    const { user } = renderWithProviders(<Harness />);
    const row = await rowOf('admin');
    await waitFor(() => {
      expect(
        within(row).queryByRole('button', { name: tt('users.resetPassword') }),
      ).not.toBeInTheDocument();
    });
    await user.click(within(row).getByRole('button', { name: tt('users.edit') }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByText(tt('users.ownHint'))).toBeInTheDocument();
    expect(within(dialog).getByRole('combobox')).toBeDisabled();
  });

  it('hides every action from a read-only user', async () => {
    signIn([PERMS.user.read]);
    renderWithProviders(<Harness />);
    await rowOf('admin');
    expect(screen.queryByRole('button', { name: tt('users.create') })).not.toBeInTheDocument();
    expect(screen.queryByRole('columnheader', { name: tt('ui.actions') })).not.toBeInTheDocument();
  });
});

describe('parseUsersSearch', () => {
  it('keeps what the list knows and drops the rest', () => {
    expect(parseUsersSearch({ q: ' sara ', role: 'admin', status: 'inactive', page: '3' })).toEqual(
      {
        q: 'sara',
        role: 'admin',
        status: 'inactive',
        page: 3,
      },
    );
    expect(parseUsersSearch({ q: '', role: '<b>', status: 'x', page: 0 })).toEqual({});
  });
});
