import { z } from 'zod';

const PASSWORD_MIN = 10;
const PASSWORD_MAX = 128;

export const changePasswordSchema = z
  .object({
    currentPassword: z
      .string()
      .min(1, { message: 'changePassword.validation.currentRequired' })
      .max(PASSWORD_MAX, { message: 'changePassword.validation.length' }),
    newPassword: z
      .string()
      .min(PASSWORD_MIN, { message: 'changePassword.validation.length' })
      .max(PASSWORD_MAX, { message: 'changePassword.validation.length' }),
    repeatPassword: z.string(),
  })
  .refine((values) => values.newPassword === values.repeatPassword, {
    path: ['repeatPassword'],
    message: 'changePassword.validation.mismatch',
  });

export type ChangePasswordValues = z.infer<typeof changePasswordSchema>;

export const CHANGE_PASSWORD_FIELDS = [
  'currentPassword',
  'newPassword',
] as const;

export const defaultChangePassword: ChangePasswordValues = {
  currentPassword: '',
  newPassword: '',
  repeatPassword: '',
};
