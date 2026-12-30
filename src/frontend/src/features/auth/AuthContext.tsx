/* eslint-disable react-refresh/only-export-components */
import { useQueryClient } from '@tanstack/react-query';
import {
  createContext,
  type ReactNode,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from 'react';
import { registerSessionInvalidatedHandler } from '@/api/httpClient';
import {
  demoLoginApi,
  getCurrentUserApi,
  loginApi,
  logoutApi,
  type LoginPayload,
  registerOrganizationApi,
  type RegisterOrganizationPayload,
} from '@/features/auth/authApi';
import {
  clearAuthSession,
  loadAuthSession,
  saveAuthSession,
} from '@/features/auth/authStorage';
import type { AuthenticatedUser } from '@/types/auth';

interface AuthContextValue {
  user: AuthenticatedUser | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (payload: LoginPayload) => Promise<void>;
  demoLogin: (role: 'Owner' | 'Agent' | 'Requester') => Promise<void>;
  registerOrganization: (payload: RegisterOrganizationPayload) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [user, setUser] = useState<AuthenticatedUser | null>(() => loadAuthSession()?.user ?? null);
  const [isLoading, setIsLoading] = useState<boolean>(() => Boolean(loadAuthSession()));

  useEffect(() => {
    registerSessionInvalidatedHandler(() => {
      setUser(null);
    });

    const existing = loadAuthSession();
    if (!existing) {
      setIsLoading(false);
      return () => registerSessionInvalidatedHandler(null);
    }

    let cancelled = false;
    void getCurrentUserApi()
      .then((freshUser) => {
        if (!cancelled) {
          setUser(freshUser);
        }
      })
      .catch(() => {
        if (!cancelled) {
          clearAuthSession();
          setUser(null);
        }
      })
      .finally(() => {
        if (!cancelled) {
          setIsLoading(false);
        }
      });

    return () => {
      cancelled = true;
      registerSessionInvalidatedHandler(null);
    };
  }, []);

  const login = useCallback(async (payload: LoginPayload) => {
    const authResponse = await loginApi(payload);
    queryClient.clear();
    saveAuthSession(authResponse);
    setUser(authResponse.user);
  }, [queryClient]);

  const demoLogin = useCallback(async (role: 'Owner' | 'Agent' | 'Requester') => {
    const authResponse = await demoLoginApi(role);
    queryClient.clear();
    saveAuthSession(authResponse);
    setUser(authResponse.user);
  }, [queryClient]);

  const registerOrganization = useCallback(async (payload: RegisterOrganizationPayload) => {
    const authResponse = await registerOrganizationApi(payload);
    queryClient.clear();
    saveAuthSession(authResponse);
    setUser(authResponse.user);
  }, [queryClient]);

  const logout = useCallback(async () => {
    const session = loadAuthSession();
    clearAuthSession();
    queryClient.clear();
    setUser(null);
    if (session?.refreshToken) {
      try {
        await logoutApi(session.refreshToken);
      } catch {
        // Ignore network errors during sign out
      }
    }
  }, [queryClient]);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isAuthenticated: Boolean(user),
      isLoading,
      login,
      demoLogin,
      registerOrganization,
      logout,
    }),
    [user, isLoading, login, demoLogin, registerOrganization, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used within an AuthProvider.');
  }
  return ctx;
}
