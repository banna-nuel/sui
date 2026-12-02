import { randomBytes } from 'node:crypto';
import { rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { defineConfig } from '@playwright/test';
import { API_URL, WEB_PORT, WEB_URL } from './e2e/servers';

/**
 * Recorrido de punta a punta con el Microsoft Edge instalado (no descarga navegadores).
 * El PC es el agente real (src/Sui.Agent), lanzado por la prueba con una carpeta temporal.
 * Levanta su propia API (puerto 5299, base sui-e2e.db nueva en cada corrida, claves aleatorias)
 * y su propio Vite (puerto 5174), sin tocar los de desarrollo.
 *
 *   npm run e2e
 */

// Solo el proceso principal prepara la base (los workers de Playwright también cargan este archivo).
if (!process.env.TEST_WORKER_INDEX) {
  for (const suffix of ['', '-shm', '-wal']) {
    rmSync(fileURLToPath(new URL(`../Sui.Api/sui-e2e.db${suffix}`, import.meta.url)), { force: true });
  }
}

const randomKey = () => randomBytes(48).toString('base64');

export default defineConfig({
  testDir: './e2e',
  timeout: 180_000,
  expect: { timeout: 15_000 },
  workers: 1,
  reporter: [['list']],
  use: {
    baseURL: WEB_URL,
    channel: 'msedge',
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'escritorio', use: { viewport: { width: 1440, height: 900 } } },
    { name: 'tablet', use: { viewport: { width: 834, height: 1112 }, hasTouch: true } },
    { name: 'movil', use: { viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true } },
  ],
  webServer: [
    {
      command: 'dotnet run --no-launch-profile',
      cwd: fileURLToPath(new URL('../Sui.Api/', import.meta.url)),
      url: `${API_URL}/openapi/v1.json`,
      timeout: 240_000,
      reuseExistingServer: false,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: API_URL,
        ConnectionStrings__Sui: 'Data Source=sui-e2e.db',
        Jwt__SigningKey: randomKey(),
        Security__HashingKey: randomKey(),
        WebApp__BaseUrl: WEB_URL,
        WebApp__AllowedOrigins__0: WEB_URL,
        RateLimits__AuthPerMinute: '1000',
        RateLimits__DevicesPerMinute: '1000',
        RateLimits__PairingPerMinute: '1000',
        RateLimits__AccountPerMinute: '1000',
        RateLimits__AgentPerMinute: '1000',
      },
    },
    {
      command: `npx vite --port ${WEB_PORT} --strictPort`,
      url: WEB_URL,
      timeout: 60_000,
      reuseExistingServer: false,
      env: { SUI_API_URL: API_URL },
    },
  ],
});
