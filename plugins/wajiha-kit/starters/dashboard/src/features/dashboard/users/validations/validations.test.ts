import { describe, expect, it } from 'vitest';
import { makeUser } from '../user-test-utils';
import {
  defaultUserForm,
  resetPasswordSchema,
  userSchema,
  toNewUserPayload,
  toUserFormValues,
  toUserPayload,
  type UserValues,
} from './validations';

const VALID: UserValues = {
  username: 'sample.user',
  password: 'long enough',
  name: 'Sample user',
  role: 'viewer',
  isActive: true,
};

const NEW_PERSON = { isNew: true };

function problems(values: Partial<UserValues>, options = NEW_PERSON): string[] {
  const result = userSchema(options).safeParse({ ...VALID, ...values });
  return (result.error?.issues ?? []).map(
    (issue) => `${issue.path.join('.')}: ${issue.message}`,
  );
}

describe('userSchema', () => {
  it('needs every field of a new person', () => {
    expect(problems({})).toEqual([]);
    expect(problems(defaultUserForm)).toEqual(
      expect.arrayContaining([
        'name: users.validation.nameRequired',
        'username: users.validation.usernameRequired',
        'password: users.validation.passwordLength',
        'role: users.validation.roleRequired',
      ]),
    );
  });

  it('asks for no username or password on an edit', () => {
    expect(problems({ username: '', password: '' }, { isNew: false })).toEqual(
      [],
    );
  });
});

describe('resetPasswordSchema', () => {
  it.each([
    ['x'.repeat(9), false],
    ['x'.repeat(10), true],
    ['x'.repeat(128), true],
    ['x'.repeat(129), false],
  ])('accepts 10 to 128 characters', (newPassword, isValid) => {
    expect(resetPasswordSchema.safeParse({ newPassword }).success).toBe(
      isValid,
    );
  });
});

describe('payloads', () => {
  it('sends a loaded person back unchanged', () => {
    const person = makeUser({ isActive: false });
    expect(toUserPayload(toUserFormValues(person))).toEqual({
      name: person.name,
      role: person.role,
      isActive: false,
    });
  });

  it('trims names but not the password', () => {
    expect(
      toNewUserPayload({
        ...VALID,
        username: ' sample ',
        password: ' long enough ',
      }),
    ).toMatchObject({ username: 'sample', password: ' long enough ' });
  });

  it('leaves a role this app does not know for the user to choose', () => {
    expect(toUserFormValues(makeUser({ role: 'other' })).role).toBe('');
  });
});
