import createClient from 'openapi-fetch';
import { getFreshAccessToken, refreshSession } from '../auth/session';
import type { paths } from './schema';

/** Rutas que no llevan token de acceso ni reintentan con refresh. */
const SESSION_PATHS = new Set(['/api/auth/login', '/api/auth/register', '/api/auth/refresh', '/api/auth/logout']);

/**
 * Cliente tipado de la API (tipos generados desde OpenAPI con `npm run gen:api`).
 * Añade el token de acceso y, si la API responde 401, refresca una vez y reintenta.
 */
export const api = createClient<paths>({ fetch: authorizedFetch });

async function authorizedFetch(request: Request): Promise<Response> {
  if (SESSION_PATHS.has(new URL(request.url).pathname)) {
    return fetch(request);
  }

  const retry = request.clone();
  const response = await fetch(await withAccessToken(request));
  if (response.status !== 401) {
    return response;
  }

  // Si el refresh falla, la sesión termina y la app vuelve al login.
  const refreshed = await refreshSession();
  return refreshed ? fetch(await withAccessToken(retry)) : response;
}

async function withAccessToken(request: Request): Promise<Request> {
  const token = await getFreshAccessToken();
  if (!token) {
    return request;
  }

  const headers = new Headers(request.headers);
  headers.set('Authorization', `Bearer ${token}`);
  return new Request(request, { headers });
}
