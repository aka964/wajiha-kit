import { describe, expect, it } from 'vitest';
import { changePasswordSchema, profileSchema } from './validations';

function issues(
  schema: typeof profileSchema | typeof changePasswordSchema,
  values: unknown,
): string[] {
  const result = schema.safeParse(values);
  return result.success ? [] : result.error.issues.map((issue) => issue.message);
}

describe('profileSchema', () => {
  it('needs a name of at most 150 characters', () => {
    expect(issues(profileSchema, { displayName: ' ' })).toEqual(['settings.nameRequired']);
    expect(issues(profileSchema, { displayName: 'Demo Admin' })).toEqual([]);
    expect(issues(profileSchema, { displayName: 'x'.repeat(151) })).toEqual(['settings.nameMax']);
  });
});

describe('changePasswordSchema', () => {
  it('needs the current password, a long enough new one, and the same twice', () => {
    const good = {
      currentPassword: 'x',
      newPassword: 'long-enough-1',
      repeatPassword: 'long-enough-1',
    };
    expect(issues(changePasswordSchema, good)).toEqual([]);
    expect(issues(changePasswordSchema, { ...good, currentPassword: '' })).toEqual([
      'settings.currentPasswordRequired',
    ]);
    expect(
      issues(changePasswordSchema, { ...good, newPassword: 'short', repeatPassword: 'short' }),
    ).toEqual(['settings.passwordLength']);
    expect(issues(changePasswordSchema, { ...good, repeatPassword: 'long-enough-2' })).toEqual([
      'settings.passwordMismatch',
    ]);
  });
});
