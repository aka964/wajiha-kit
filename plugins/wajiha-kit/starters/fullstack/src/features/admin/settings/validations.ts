import { z } from '@/shared/lib/zod';

export const NAME_MAX = 150;
export const PASSWORD_MIN = 10;
export const PASSWORD_MAX = 128;

export const profileSchema = z.object({
  displayName: z
    .string()
    .trim()
    .min(1, { message: 'settings.nameRequired' })
    .max(NAME_MAX, { message: 'settings.nameMax' }),
});

export type ProfileValues = z.infer<typeof profileSchema>;

export const EMPTY_PROFILE: ProfileValues = { displayName: '' };

/** Not trimmed: a space is part of a password. */
export const passwordRule = z
  .string()
  .min(PASSWORD_MIN, { message: 'settings.passwordLength' })
  .max(PASSWORD_MAX, { message: 'settings.passwordLength' });

export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, { message: 'settings.currentPasswordRequired' }),
    newPassword: passwordRule,
    repeatPassword: z.string(),
  })
  .refine((values) => values.newPassword === values.repeatPassword, {
    path: ['repeatPassword'],
    message: 'settings.passwordMismatch',
  });

export type ChangePasswordValues = z.infer<typeof changePasswordSchema>;

export const EMPTY_CHANGE_PASSWORD: ChangePasswordValues = {
  currentPassword: '',
  newPassword: '',
  repeatPassword: '',
};
