import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import {
  clearAuthState,
  loadAuthState,
  saveAuthState,
  saveStoredUser,
  type AuthState,
} from '@/features/auth/lib/auth';
import { getCurrentUser } from '@/features/auth/services/user';
import { ApiError } from '@/shared/api/errors';
import type { UserDto, UserLoginDto } from '@/features/auth/types';

type AuthContextValue = {
  user: UserDto | null;
  accessToken: string | null;
  isAuthenticated: boolean;
  login: (loginData: UserLoginDto) => void;
  logout: () => void;
};

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export const AuthProvider = ({ children }: { children: ReactNode }) => {
  const [state, setState] = useState<AuthState | null>(() => loadAuthState());

  const login = useCallback((loginData: UserLoginDto) => {
    const nextState: AuthState = {
      user: loginData.user,
      accessToken: loginData.accessToken,
    };

    saveAuthState(nextState);
    setState(nextState);
  }, []);

  const logout = useCallback(() => {
    clearAuthState();
    setState(null);
  }, []);

  useEffect(() => {
    const token = state?.accessToken;
    if (!token) return;

    let active = true;

    void getCurrentUser()
      .then((user) => {
        if (!active) return;
        saveStoredUser(user);
        setState((prev) => (prev ? { ...prev, user } : prev));
      })
      .catch((err) => {
        if (!active) return;
        const status = err instanceof ApiError ? err.status : undefined;
        if (status === 401 || status === 404) {
          clearAuthState();
          setState(null);
        }
        // Transient/network errors: keep the stored session.
      });

    return () => {
      active = false;
    };
    // Intentionally run once on mount to restore/validate the stored session.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      user: state?.user ?? null,
      accessToken: state?.accessToken ?? null,
      isAuthenticated: state !== null,
      login,
      logout,
    }),
    [state, login, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};

// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = (): AuthContextValue => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }

  return context;
};
