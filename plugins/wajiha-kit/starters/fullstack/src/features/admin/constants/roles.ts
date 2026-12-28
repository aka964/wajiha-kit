/** The roles a user can be given: the API's `Roles`, written the same way. */
export const ROLES = ['admin', 'viewer'] as const;

export type Role = (typeof ROLES)[number];

/** Locale keys of the role names (users/locales). */
const ROLE_LABELS: Record<Role, string> = {
  admin: 'users.roleAdmin',
  viewer: 'users.roleViewer',
};

export const isRole = (value: unknown): value is Role => ROLES.some((role) => role === value);

/** A role this app does not know shows its own name: i18next answers a missing key with the key. */
export const roleLabel = (role: string): string => (isRole(role) ? ROLE_LABELS[role] : role);
