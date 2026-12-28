import { z } from '@/shared/lib/zod';
import { ROLES } from '../constants/roles';
import { passwordRule } from '../settings/validations';

/** The user form. Limits match the API; messages are i18n keys. The user name and password are given once. */
export const userSchema = (isNew: boolean) =>
  z
    .object({
      username: z.string().trim().max(100, { message: 'users.usernameMax' }),
      password: z.string(),
      name: z
        .string()
        .trim()
        .min(1, { message: 'users.nameRequired' })
        .max(150, { message: 'users.nameMax' }),
      role: z.enum(['', ...ROLES]),
      isActive: z.boolean(),
    })
    .superRefine((values, ctx) => {
      const report = (field: string, message: string) => {
        ctx.addIssue({ code: 'custom', path: [field], message });
      };
      if (isNew && values.username === '') {
        report('username', 'users.usernameRequired');
      }
      if (isNew && !passwordRule.safeParse(values.password).success) {
        report('password', 'users.passwordLength');
      }
      if (values.role === '') {
        report('role', 'users.roleRequired');
      }
    });

export type UserValues = z.infer<ReturnType<typeof userSchema>>;

export const EMPTY_USER: UserValues = {
  username: '',
  password: '',
  name: '',
  role: '',
  isActive: true,
};

/** The inputs of the user form: the names a backend field error can be shown under. */
export const USER_FIELDS: readonly (keyof UserValues)[] = [
  'username',
  'password',
  'name',
  'role',
  'isActive',
];

export const resetPasswordSchema = z.object({ newPassword: passwordRule });

export type ResetPasswordValues = z.infer<typeof resetPasswordSchema>;
