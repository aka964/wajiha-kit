import { privateApi } from '../api/client';
import { endpoints } from '../api/endpoints';
import type { ChangePasswordRequest, Me, RenameMeRequest } from '../types/api';

export async function fetchMe(): Promise<Me> {
  const { data } = await privateApi.get<Me>(endpoints.me);
  return data;
}

export async function renameMe(payload: RenameMeRequest): Promise<Me> {
  const { data } = await privateApi.put<Me>(endpoints.me, payload, {
    successMessage: 'settings.saved',
  });
  return data;
}

export async function changePassword(payload: ChangePasswordRequest): Promise<void> {
  await privateApi.post(endpoints.auth.changePassword, payload, {
    successMessage: 'settings.passwordChanged',
    silentError: true,
  });
}
