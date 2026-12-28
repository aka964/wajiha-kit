import { describe, expect, it } from 'vitest';
import { changePasswordSchema } from './change-password';

const paths = (values: unknown) =>
  changePasswordSchema
    .safeParse(values)
    .error?.issues.map((issue) => issue.path.join('.'));

describe('changePasswordSchema', () => {
  it('accepts a long enough password typed twice', () => {
    expect(
      paths({
        currentPassword: 'x',
        newPassword: 'long-enough-1',
        repeatPassword: 'long-enough-1',
      }),
    ).toBeUndefined();
  });

  it('refuses a short password and a different repetition', () => {
    expect(
      paths({
        currentPassword: '',
        newPassword: 'short',
        repeatPassword: 'short',
      }),
    ).toEqual(['currentPassword', 'newPassword']);
    expect(
      paths({
        currentPassword: 'x',
        newPassword: 'long-enough-1',
        repeatPassword: 'long-enough-2',
      }),
    ).toEqual(['repeatPassword']);
  });
});
