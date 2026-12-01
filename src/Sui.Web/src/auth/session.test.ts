import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const authResponse = {
  accessToken: 'token-de-prueba',
  accessTokenExpiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
  refreshToken: null,
  refreshTokenExpiresAt: new Date(Date.now() + 30 * 86_400_000).toISOString(),
  sessionId: '00000000-0000-0000-0000-000000000001',
  user: { id: '00000000-0000-0000-0000-000000000002', email: 'ana@sui.test', createdAt: new Date().toISOString() },
};

const okResponse = () => new Response(JSON.stringify(authResponse), { status: 200 });

// Cada prueba carga el módulo de cero: la sesión vive en variables del módulo.
const loadSession = () => import('./session');

describe('refreshSession', () => {
  beforeEach(() => {
    vi.resetModules();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('hace un solo refresh aunque varias partes lo pidan a la vez', async () => {
    let respond: (response: Response) => void = () => {};
    const fetchMock = vi.fn(() => new Promise<Response>((resolve) => (respond = resolve)));
    vi.stubGlobal('fetch', fetchMock);
    const { refreshSession, getSnapshot } = await loadSession();

    const calls = [refreshSession(), refreshSession(), refreshSession()];
    await vi.waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));
    respond(okResponse());

    expect(await Promise.all(calls)).toEqual([true, true, true]);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(getSnapshot()).toMatchObject({ isAuthenticated: true, user: { email: 'ana@sui.test' } });
  });

  it('cuando termina, un nuevo refresh vuelve a llamar a la API', async () => {
    const fetchMock = vi.fn(async () => okResponse());
    vi.stubGlobal('fetch', fetchMock);
    const { refreshSession } = await loadSession();

    await refreshSession();
    await refreshSession();

    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it('usa un Web Lock para que dos pestañas no roten el token a la vez', async () => {
    const request = vi.fn((_name: string, work: () => Promise<unknown>) => work());
    vi.stubGlobal('navigator', { locks: { request } });
    vi.stubGlobal('fetch', vi.fn(async () => okResponse()));
    const { refreshSession } = await loadSession();

    await refreshSession();

    expect(request).toHaveBeenCalledWith('sui-auth-refresh', expect.any(Function));
  });

  it('si el refresh falla, la sesión termina', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(null, { status: 401 })));
    const { refreshSession, getSnapshot, getFreshAccessToken } = await loadSession();

    expect(await refreshSession()).toBe(false);
    expect(getSnapshot().isAuthenticated).toBe(false);
    expect(await getFreshAccessToken()).toBeNull();
  });

  it('el token de acceso queda solo en memoria y se reutiliza mientras no está por vencer', async () => {
    const fetchMock = vi.fn(async () => okResponse());
    vi.stubGlobal('fetch', fetchMock);
    const { refreshSession, getFreshAccessToken } = await loadSession();

    await refreshSession();

    expect(await getFreshAccessToken()).toBe('token-de-prueba');
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });
});
