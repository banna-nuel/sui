import { createContext, useCallback, useContext, useEffect, useMemo, useState, useSyncExternalStore } from 'react';
import type { ReactNode } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import { unwrap } from '../api/errors';
import { endSession, getSnapshot, refreshSession, startSession, subscribe } from './session';
import type { UserDto } from './session';

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous';

interface AuthContextValue {
  status: AuthStatus;
  user: UserDto | null;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const session = useSyncExternalStore(subscribe, getSnapshot);
  const [restored, setRestored] = useState(false);

  // Al abrir la app, intenta recuperar la sesión con la cookie del refresh token.
  useEffect(() => {
    let active = true;
    void refreshSession().finally(() => {
      if (active) {
        setRestored(true);
      }
    });
    return () => {
      active = false;
    };
  }, []);

  // Si la sesión termina (logout o refresh fallido), se borra todo lo guardado en caché.
  useEffect(() => {
    if (restored && !session.isAuthenticated) {
      queryClient.clear();
    }
  }, [restored, session.isAuthenticated, queryClient]);

  const login = useCallback(async (email: string, password: string) => {
    const auth = await unwrap(api.POST('/api/auth/login', { body: { email, password, client: 'Web' } }));
    startSession(auth);
  }, []);

  const register = useCallback(
    async (email: string, password: string) => {
      await unwrap(api.POST('/api/auth/register', { body: { email, password } }));
      await login(email, password);
    },
    [login],
  );

  const logout = useCallback(async () => {
    try {
      await api.POST('/api/auth/logout', {});
    } finally {
      endSession();
    }
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      status: !restored ? 'loading' : session.isAuthenticated ? 'authenticated' : 'anonymous',
      user: session.user,
      login,
      register,
      logout,
    }),
    [restored, session, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth debe usarse dentro de AuthProvider.');
  }

  return context;
}
