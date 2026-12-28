import { describe, expect, it } from 'vitest';
import i18n from '@/lib/i18n/i18n';
import { makeUser } from '../user-test-utils';
import { getUserRowActions } from './user-actions';

function actionsFor(canUpdate: boolean, ownId: string) {
  return getUserRowActions(makeUser({ id: 'user-1' }), {
    t: i18n.t,
    can: () => canUpdate,
    ownId,
    onEdit: () => {},
    onResetPassword: () => {},
  });
}

/** The actions the row shows but does not let the user take. */
function blockedFor(ownId: string): string[] {
  return actionsFor(true, ownId)
    .filter((action) => action.disabledReason)
    .map((action) => action.id);
}

describe('getUserRowActions', () => {
  it('offers nothing to someone who may not change users', () => {
    expect(actionsFor(false, 'other')).toEqual([]);
  });

  it('blocks resetting only one’s own password, with the reason', () => {
    expect(blockedFor('other')).toEqual([]);
    expect(blockedFor('user-1')).toEqual(['reset-password']);
  });
});
