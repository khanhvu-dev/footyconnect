import type { UserDto } from '@/features/auth/types';

const AUTH_STORAGE_KEY = 'footyconnect.auth';

export type AuthState = {
  user: UserDto;
  accessToken: string;
};

export const loadAuthState = (): AuthState | null => {
  try {
    const raw = localStorage.getItem(AUTH_STORAGE_KEY);
    if (!raw) {
      return null;
    }

    return JSON.parse(raw) as AuthState;
  } catch {
    return null;
  }
};

export const saveAuthState = (state: AuthState): void => {
  localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(state));
};

export const clearAuthState = (): void => {
  localStorage.removeItem(AUTH_STORAGE_KEY);
};

export const getStoredAccessToken = (): string | null => {
  return loadAuthState()?.accessToken ?? null;
};