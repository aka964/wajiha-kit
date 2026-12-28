import { z } from 'zod';
import { ROLES } from '@/constants/roles';
import { limited } from '@/validations/limits';
import type { NewUserPayload, UserPayload, UserRow } from '../types/types';

export const PASSWORD_MIN = 10;
export const PASSWORD_MAX = 128;

/** Not trimmed: a space is part of a password. */
const passwordRule = z
  .string()
  .min(PASSWORD_MIN, { message: 'users.validation.passwordLength' })
  .max(PASSWORD_MAX, { message: 'users.validation.passwordLength' });

interface UserSchemaOptions {
  /** Username and password are given once, when the person is added. */
  isNew: boolean;
}

const shape = z.object({
  username: limited(100),
  password: z.string(),
  name: limited(150).min(1, { message: 'users.validation.nameRequired' }),
  role: z.enum(['', ...ROLES]),
  isActive: z.boolean(),
});

export type UserValues = z.infer<typeof shape>;

export function userSchema({ isNew }: UserSchemaOptions) {
  return shape.superRefine((values, ctx) => {
    const report = (field: keyof UserValues, message: string) => {
      ctx.addIssue({ code: 'custom', path: [field], message });
    };
    if (isNew && values.username === '') {
      report('username', 'users.validation.usernameRequired');
    }
    if (isNew && !passwordRule.safeParse(values.password).success) {
      report('password', 'users.validation.passwordLength');
    }
    if (values.role === '') {
      report('role', 'users.validation.roleRequired');
    }
  });
}

/** The fields of the form, for mapping backend field errors onto inputs. */
export const USER_FORM_FIELDS = shape.keyof().options;

export const defaultUserForm: UserValues = {
  username: '',
  password: '',
  name: '',
  role: '',
  isActive: true,
};

export function toUserFormValues(person: UserRow): UserValues {
  return {
    username: person.username,
    password: '',
    name: person.name,
    role: ROLES.find((role) => role === person.role) ?? '',
    isActive: person.isActive,
  };
}

export function toUserPayload(values: UserValues): UserPayload {
  return {
    name: values.name.trim(),
    role: values.role,
    isActive: values.isActive,
  };
}

export function toNewUserPayload(values: UserValues): NewUserPayload {
  return {
    username: values.username.trim(),
    password: values.password,
    name: values.name.trim(),
    role: values.role,
  };
}

export const resetPasswordSchema = z.object({ newPassword: passwordRule });

export type ResetPasswordValues = z.infer<typeof resetPasswordSchema>;
