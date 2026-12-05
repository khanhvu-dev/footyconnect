import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import {
  clearAuthState,
  loadAuthState,
  saveAuthState,
  type AuthState,
} from '@/features/auth/lib/auth';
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