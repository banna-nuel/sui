import { expect, test } from '@playwright/test';
import type { APIRequestContext, Page } from '@playwright/test';
import jsQR from 'jsqr';
import { connectToPresenceHub } from '../../../tools/dev/simulate-pc.mjs';
import { startAgent } from './agent';
import { capture, expectAccessible, PASSWORD, signOut } from './helpers';

const OFFLINE_MESSAGE = 'Tu PC está sin conexión. Abre el agente de Sui para continuar.';

test('panel con el agente real: guía de tres pasos, código y QR, actividad, pausa, desvincular y PC sin conexión', async ({ page, request, baseURL }, testInfo) => {
  const viewport = testInfo.project.name;
  const email = `e2e-${Date.now()}-${viewport}@sui.test`;
  const pcName = viewport === 'movil' ? 'Portátil de casa' : viewport === 'tablet' ? 'PC del salón' : 'Escritorio del estudio';
  const main = page.getByRole('main');
  const panelNav = page.getByRole('navigation', { name: 'Panel' });
  const step1 = page.getByTestId('step-1');
  const step2 = page.getByTestId('step-2');
  const step3 = page.getByTestId('step-3');
  const deviceStatus = page.getByTestId('device-status');

  await test.step('registro: lleva al Resumen con el paso 1 como actual', async () => {
    await page.goto('/registro');
    await page.getByLabel('Email').fill(email);
    await page.getByLabel('Contraseña', { exact: true }).fill(PASSWORD);
    await page.getByRole('button', { name: 'Crear cuenta' }).click();

    await expect(page).toHaveURL(/\/panel$/);
    await expect(panelNav.getByRole('link', { name: 'Resumen' })).toHaveAttribute('aria-current', 'page');
    await expect(step1).toHaveAttribute('data-state', 'current');
    await expect(step2).toHaveAttribute('data-state', 'pending');
    await expect(step3).toHaveAttribute('data-state', 'locked');
    await expect(page.getByTestId('guide-no-pc')).toHaveText('Aún no hay un PC vinculado');
    await expectAccessible(page, testInfo, 'Resumen sin PC');
    await capture(page, testInfo, 'resumen-sin-pc');
  });

  await test.step('con sesión, Inicio ofrece ir al panel', async () => {
    await page.goto('/');
    await expect(main.getByRole('link', { name: 'Crear cuenta' })).toHaveCount(0);
    await main.getByRole('link', { name: 'Ir al panel' }).first().click();
    await expect(page).toHaveURL(/\/panel$/);
  });

  const agent = await startAgent(pcName);
  try {
    let claimUrl = '';
    await test.step('el agente real se registra y espera a que lo vinculen', async () => {
      claimUrl = await agent.waitForClaimUrl();
      await agent.waitForLog('Estado del agente: WaitingClaim');
    });

    await test.step('vincular desde /vincular: el paso 1 queda hecho y el 2 pasa a ser el actual', async () => {
      await page.goto(claimUrl);
      await expect(page.getByTestId('claim-device-name')).toHaveText(pcName);
      await expectAccessible(page, testInfo, 'Vincular');
      await capture(page, testInfo, 'vincular');
      await main.getByRole('button', { name: 'Vincular este PC' }).click();
      await expect(page.getByRole('heading', { name: 'PC vinculado' })).toBeVisible();
      await agent.waitForLog('Estado del agente: Online');

      await main.getByRole('link', { name: 'Ir al panel' }).click();
      await expect(deviceStatus).toContainText('En línea');
      await expect(step1).toHaveAttribute('data-state', 'done');
      await expect(step2).toHaveAttribute('data-state', 'current');
      await expect(step2.getByRole('heading', { name: 'Conecta tu celular' })).toBeVisible();
      await expectAccessible(page, testInfo, 'Resumen con el PC en línea');
      await capture(page, testInfo, 'resumen-paso-2');
    });

    let code = '';
    await test.step('paso 2: código, cuenta regresiva y QR decodificable', async () => {
      code = await getCode(page);
      await expect(page.getByTestId('countdown')).toHaveText(/^0[45]:\d\d$/);
      expect(await decodeQr(page)).toBe(`sui://pair?c=${code.replace('-', '')}`);
      await expectAccessible(page, testInfo, 'Resumen con código');
      await capture(page, testInfo, 'resumen-codigo');
    });

    const mobileToken = await loginAsMobile(request, email);
    const phone = await connectToPresenceHub(baseURL!, mobileToken);
    expect(phone.status).toBe('online');

    await test.step('el celular canjea el código: el paso 2 queda hecho sin recargar', async () => {
      await redeem(request, mobileToken, code);
      await expect(step2.getByRole('heading', { name: 'Celular conectado' })).toBeVisible();
      await expect(step2).toHaveAttribute('data-state', 'done');
      await expect(page.getByTestId('panel-lead')).toContainText('Todo listo');
      await capture(page, testInfo, 'resumen-celular-conectado');
    });

    await test.step('Actividad: agrupada por día, con filtros y "Ver todo" desde el Resumen', async () => {
      await page.getByRole('link', { name: 'Ver todo en Actividad' }).click();
      await expect(page).toHaveURL(/\/panel\/actividad$/);
      await expect(panelNav.getByRole('link', { name: 'Actividad' })).toHaveAttribute('aria-current', 'page');
      const days = page.getByTestId('activity-days');
      await expect(days.getByRole('heading', { name: 'Hoy' })).toBeVisible();
      await expect(days).toContainText('Celular conectado al PC');
      await expectAccessible(page, testInfo, 'Actividad');
      await capture(page, testInfo, 'actividad');

      await page.getByRole('button', { name: 'PC', exact: true }).click();
      await expect(page.getByRole('button', { name: 'PC', exact: true })).toHaveAttribute('aria-pressed', 'true');
      await expect(days).toContainText('PC vinculado a tu cuenta');
      await expect(days).not.toContainText('Inicio de sesión en la web');
      await capture(page, testInfo, 'actividad-filtro-pc');

      await panelNav.getByRole('link', { name: 'Resumen' }).click();
      await expect(page).toHaveURL(/\/panel$/);
    });

    await test.step('desconectar el celular desde el paso 2', async () => {
      await step2.getByRole('button', { name: 'Desconectar', exact: true }).click();
      await expect(step2.getByRole('heading', { name: 'Conecta tu celular' })).toBeVisible();
      await expect(step2).toHaveAttribute('data-state', 'current');
    });

    await test.step('pausar y reanudar: el paso 2 se bloquea y el agente lo registra en su log', async () => {
      await page.getByRole('button', { name: 'Pausar agente' }).click();
      await expect(deviceStatus).toContainText('En pausa');
      await expect(step2.getByRole('button', { name: 'Obtener código' })).toBeDisabled();
      await agent.waitForLog('Agente en pausa');
      await capture(page, testInfo, 'resumen-en-pausa');

      await page.getByRole('button', { name: 'Reanudar' }).click();
      await expect(deviceStatus).toContainText('En línea');
      await expect(step2.getByRole('button', { name: 'Obtener código' })).toBeEnabled();
      await agent.waitForLog('Agente reanudado');
    });

    await test.step('desconectar todo', async () => {
      await redeem(request, mobileToken, await getCode(page));
      await expect(step2.getByRole('heading', { name: 'Celular conectado' })).toBeVisible();

      await page.getByRole('button', { name: 'Desconectar todo' }).click();
      await page.getByRole('dialog').getByRole('button', { name: 'Desconectar todo' }).click();
      await expect(step2.getByRole('heading', { name: 'Conecta tu celular' })).toBeVisible();
      await expect(page.getByTestId('activity-list')).toContainText('Se desconectaron todos los celulares');
    });

    await test.step('desvincular desde la web: vuelve el paso 1 y el agente espera vinculación', async () => {
      await page.getByRole('button', { name: 'Desvincular este PC' }).click();
      const dialog = page.getByRole('dialog');
      await expect(dialog).toContainText('Tendrás que volver a vincularlo desde el agente');
      await dialog.getByRole('button', { name: 'Desvincular', exact: true }).click();

      await expect(page.getByTestId('guide-no-pc')).toHaveText('Aún no hay un PC vinculado');
      await expect(step1).toHaveAttribute('data-state', 'current');
      await expect(page.getByTestId('activity-list')).toContainText('PC desvinculado');

      claimUrl = await agent.waitForClaimUrl(claimUrl);
      await agent.waitForLog('Estado del agente: WaitingClaim', 2);
    });

    await test.step('vincular de nuevo y apagar el agente: sin conexión no se pueden pedir códigos', async () => {
      await page.goto(claimUrl);
      await main.getByRole('button', { name: 'Vincular este PC' }).click();
      await expect(page.getByRole('heading', { name: 'PC vinculado' })).toBeVisible();
      await agent.waitForLog('Estado del agente: Online', 2);
      await main.getByRole('link', { name: 'Ir al panel' }).click();
      await expect(deviceStatus).toContainText('En línea');

      await agent.stop();
      await expect(deviceStatus).toContainText('Sin conexión');
      await expect(step2.getByRole('button', { name: 'Obtener código' })).toBeDisabled();
      await expect(step2.getByTestId('pairing-blocker')).toHaveText(OFFLINE_MESSAGE);
      await expect(page.getByTestId('panel-lead')).toContainText('sin conexión');
      await expectAccessible(page, testInfo, 'Resumen con el PC sin conexión');
      await capture(page, testInfo, 'resumen-sin-conexion');

      // La API también lo rechaza, aunque alguien se salte la web.
      const token = await webToken(request, email);
      const devices = await (await request.get('/api/devices', { headers: { Authorization: `Bearer ${token}` } })).json();
      const response = await request.post('/api/pairing/sessions', {
        data: { deviceId: devices[0].device.id },
        headers: { Authorization: `Bearer ${token}` },
      });
      expect(response.status()).toBe(409);
      expect((await response.json()).code).toBe('device.offline');
    });

    await phone.close?.();

    await test.step('Ayuda también desde el panel, y cerrar sesión', async () => {
      await panelNav.getByRole('link', { name: 'Ayuda' }).click();
      await expect(page).toHaveURL(/\/ayuda$/);
      await expect(page.getByRole('navigation', { name: 'Principal' }).getByRole('link', { name: 'Ayuda' })).toHaveAttribute('aria-current', 'page');
      await signOut(page);
    });
  } finally {
    await agent.stop();
    const log = agent.log();
    await testInfo.attach('agente.log', { body: log, contentType: 'text/plain' });
    console.log(log.split('\n').filter((line) => /Estado del agente|Agente (en pausa|reanudado)|vinculado|desvincul/.test(line)).join('\n'));
    await agent.dispose();
  }
});

async function getCode(page: Page): Promise<string> {
  await page.getByTestId('step-2').getByRole('button', { name: /^Obtener (otro )?código$/ }).click();
  const code = page.getByTestId('pairing-code');
  await expect(code).toHaveText(/^[A-Z0-9]{4}-[A-Z0-9]{4}$/);
  return (await code.textContent()) ?? '';
}

async function loginAsMobile(request: APIRequestContext, email: string): Promise<string> {
  const response = await request.post('/api/auth/login', { data: { email, password: PASSWORD, client: 'Mobile' } });
  expect(response.ok()).toBe(true);
  return (await response.json()).accessToken as string;
}

/** Token de una sesión web aparte (no toca la de la página). */
async function webToken(request: APIRequestContext, email: string): Promise<string> {
  const response = await request.post('/api/auth/login', { data: { email, password: PASSWORD, client: 'Web' } });
  expect(response.ok()).toBe(true);
  return (await response.json()).accessToken as string;
}

async function redeem(request: APIRequestContext, mobileToken: string, code: string) {
  const response = await request.post('/api/pairing/redeem', {
    data: { code },
    headers: { Authorization: `Bearer ${mobileToken}` },
  });
  expect(response.ok()).toBe(true);
}

/** Dibuja el QR que se ve en pantalla en un canvas y lo decodifica con jsQR, como haría una cámara. */
async function decodeQr(page: Page): Promise<string | null> {
  const { pixels, size } = await page.getByTestId('pairing-qr').evaluate(async (svg) => {
    const image = new Image();
    image.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(new XMLSerializer().serializeToString(svg))}`;
    await image.decode();
    const canvasSize = 320;
    const canvas = document.createElement('canvas');
    canvas.width = canvasSize;
    canvas.height = canvasSize;
    const context = canvas.getContext('2d')!;
    context.drawImage(image, 0, 0, canvasSize, canvasSize);
    return { pixels: Array.from(context.getImageData(0, 0, canvasSize, canvasSize).data), size: canvasSize };
  });

  return jsQR(Uint8ClampedArray.from(pixels), size, size)?.data ?? null;
}
