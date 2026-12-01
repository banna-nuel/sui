import type { components } from '../api/schema';

export type AuthResponse = components['schemas']['AuthResponse'];
export type UserDto = components['schemas']['UserDto'];

export interface SessionSnapshot {
  isAuthenticated: boolean;
  user: UserDto | null;
}

/**
 * Sesión del navegador.
 * - El token de acceso vive SOLO en memoria (se pierde al recargar y se recupera con un refresh).
 * - El refresh token vive en una cookie HttpOnly que pone la API; este código nunca lo ve.
 * - Un solo refresh a la vez: una promesa compartida dentro de la pestaña y un Web Lock entre
 *   pestañas, para que dos pestañas no roten el mismo token al mismo tiempo.
 */
const REFRESH_LOCK_NAME = 'sui-auth-refresh';
const EXPIRY_MARGIN_MS = 60_000;

let accessToken: string | null = null;
let accessTokenExpiresAt = 0;
let snapshot: SessionSnapshot = { isAuthenticated: false, user: null };
let refreshInFlight: Promise<boolean> | null = null;
const listeners = new Set<() => void>();

export function subscribe(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function getSnapshot(): SessionSnapshot {
  return snapshot;
}

export function startSession(auth: AuthResponse): void {
  accessToken = auth.accessToken;
  accessTokenExpiresAt = Date.parse(auth.accessTokenExpiresAt);
  setSnapshot({ isAuthenticated: true, user: auth.user });
}

export function endSession(): void {
  accessToken = null;
  accessTokenExpiresAt = 0;
  setSnapshot({ isAuthenticated: false, user: null });
}

/**
 * Pide un token de acceso nuevo usando la cookie. Si ya hay un refresh en curso en esta
 * pestaña, devuelve el mismo. Resuelve true si la sesión sigue viva.
 */
export function refreshSession(): Promise<boolean> {
  refreshInFlight ??= withRefreshLock(requestRefresh).finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
}

/** Token listo para usar. Si está por vencer, lo renueva antes. Null si no hay sesión. */
export async function getFreshAccessToken(): Promise<string | null> {
  if (!accessToken) {
    return null;
  }

  if (Date.now() < accessTokenExpiresAt - EXPIRY_MARGIN_MS) {
    return accessToken;
  }

  return (await refreshSession()) ? accessToken : null;
}

async function requestRefresh(): Promise<boolean> {
  try {
    const response = await fetch('/api/auth/refresh', { method: 'POST', credentials: 'same-origin' });
    if (!response.ok) {
      endSession();
      return false;
    }

    startSession((await response.json()) as AuthResponse);
    return true;
  } catch {
    endSession();
    return false;
  }
}

/** Web Locks API: si otra pestaña está refrescando, esta espera a que termine. */
function withRefreshLock<T>(work: () => Promise<T>): Promise<T> {
  const locks = globalThis.navigator?.locks;
  return locks ? locks.request(REFRESH_LOCK_NAME, work) : work();
}

function setSnapshot(next: SessionSnapshot): void {
  snapshot = next;
  listeners.forEach((listener) => listener());
}
