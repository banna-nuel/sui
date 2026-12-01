import { expect, test } from '@playwright/test';
import type { APIRequestContext, Page } from '@playwright/test';
import jsQR from 'jsqr';
import { connectToPresenceHub, startSimulatedPc } from '../../../tools/dev/simulate-pc.mjs';

const PASSWORD = 'contrasena-e2e-123';
const CAPTURES = '../../reportes/capturas';

test('recorrido completo: registro, vincular PC, emparejar, desconectar, pausar y cerrar sesión', async ({ page, request, baseURL }, testInfo) => {
  const viewport = testInfo.project.name;
  const email = `e2e-${Date.now()}-${viewport}@sui.test`;
  const pcName = viewport === 'movil' ? 'Portátil de casa' : 'Escritorio del estudio';
  const capture = (name: string) => page.screenshot({ path: `${CAPTURES}/03-${name}-${viewport}.png`, fullPage: true });
  const pairingCard = page.getByRole('region', { name: 'Emparejar celular' });
  const deviceStatus = page.getByTestId('device-status');

  await test.step('registro por la interfaz', async () => {
    if (viewport === 'movil') {
      // El héroe debe mostrar la flor completa también en pantallas de 360 px.
      await page.setViewportSize({ width: 360, height: 740 });
      await page.goto('/login');
      await expect(page.getByRole('heading', { name: 'Hola de nuevo' })).toBeVisible();
      await page.screenshot({ path: `${CAPTURES}/03-login-360px-movil.png` });
      await page.setViewportSize({ width: 390, height: 844 });
    }

    await page.goto('/login');
    await expect(page.getByRole('heading', { name: 'Hola de nuevo' })).toBeVisible();
    await capture('login');

    await page.getByRole('link', { name: 'Crear cuenta' }).click();
    await expect(page.getByRole('heading', { name: 'Crea tu cuenta' })).toBeVisible();
    await page.getByLabel('Email').fill(email);
    await page.getByLabel('Contraseña', { exact: true }).fill(PASSWORD);
    await capture('registro');
    await page.getByRole('button', { name: 'Crear cuenta' }).click();

    await expect(pairingCard.getByRole('heading', { name: 'Aún no hay un PC vinculado' })).toBeVisible();
    await capture('dashboard-sin-pc');
  });

  await test.step('cerrar sesión e iniciar sesión', async () => {
    await signOut(page);
    await page.getByLabel('Email').fill(email);
    await page.getByLabel('Contraseña', { exact: true }).fill(PASSWORD);
    await page.getByRole('button', { name: 'Iniciar sesión' }).click();
    await expect(pairingCard.getByRole('heading', { name: 'Aún no hay un PC vinculado' })).toBeVisible();
  });

  const pc = await startSimulatedPc({ webUrl: baseURL!, name: pcName });

  await test.step('vincular el PC simulado desde /vincular', async () => {
    await page.goto(pc.claimUrl);
    await expect(page.getByTestId('claim-device-name')).toHaveText(pcName);
    await capture('vincular');
    await page.getByRole('button', { name: 'Vincular este PC' }).click();
    await expect(page.getByRole('heading', { name: 'PC vinculado' })).toBeVisible();

    await pc.waitUntilOnline();
    await page.getByRole('link', { name: 'Ir al panel' }).click();
    await expect(deviceStatus).toContainText('En línea');
    await capture('dashboard-pc-en-linea');
  });

  let code = '';
  await test.step('obtener código, ver la cuenta regresiva y decodificar el QR', async () => {
    code = await getCode(page);
    await expect(page.getByTestId('countdown')).toHaveText(/^0[45]:\d\d$/);
    expect(await decodeQr(page)).toBe(`sui://pair?c=${code.replace('-', '')}`);
    await capture('dashboard-codigo');
  });

  const mobileToken = await loginAsMobile(request, email);
  const phone = await connectToPresenceHub(baseURL!, mobileToken);
  expect(phone.status).toBe('online');

  await test.step('el celular canjea el código y la tarjeta cambia sin recargar', async () => {
    await redeem(request, mobileToken, code);
    await expect(pairingCard.getByRole('heading', { name: 'Celular conectado' })).toBeVisible();
    await capture('dashboard-celular-conectado');
  });

  await test.step('desconectar', async () => {
    await pairingCard.getByRole('button', { name: 'Desconectar', exact: true }).click();
    await expect(pairingCard.getByRole('heading', { name: 'Conecta tu celular' })).toBeVisible();
  });

  await test.step('pausar y reanudar el agente', async () => {
    await page.getByRole('button', { name: 'Pausar agente' }).click();
    await expect(deviceStatus).toContainText('En pausa');
    await expect(pairingCard.getByRole('button', { name: 'Obtener código' })).toBeDisabled();
    await capture('dashboard-en-pausa');

    // Captura real del viewport (no de página completa) con los botones a la vista y el aviso visible.
    const resume = page.getByRole('button', { name: 'Reanudar' });
    await resume.scrollIntoViewIfNeeded();
    const toast = page.getByRole('status').filter({ hasText: 'Agente en pausa' }).locator('div').first();
    await page.screenshot({ path: `${CAPTURES}/03-avisos-viewport-${viewport}.png` });
    const [toastBox, resumeBox] = [await toast.boundingBox(), await resume.boundingBox()];
    const overlaps = !!toastBox && !!resumeBox && toastBox.y < resumeBox.y + resumeBox.height && resumeBox.y < toastBox.y + toastBox.height;
    testInfo.annotations.push({ type: 'aviso-sobre-boton', description: String(overlaps) });
    // Aunque coincidan en pantalla, el aviso no captura toques: el botón sigue funcionando.
    expect(await page.getByRole('status').filter({ hasText: 'Agente en pausa' }).evaluate((element) => getComputedStyle(element).pointerEvents)).toBe('none');

    await page.getByRole('button', { name: 'Reanudar' }).click();
    await expect(deviceStatus).toContainText('En línea');
  });

  await test.step('desconectar todo', async () => {
    const secondCode = await getCode(page);
    await redeem(request, mobileToken, secondCode);
    await expect(pairingCard.getByRole('heading', { name: 'Celular conectado' })).toBeVisible();

    await page.getByRole('button', { name: 'Desconectar todo' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Desconectar todo' }).click();
    await expect(pairingCard.getByRole('heading', { name: 'Conecta tu celular' })).toBeVisible();
    await expect(page.getByTestId('activity-list')).toContainText('Se desconectaron todos los celulares');
  });

  await test.step('el PC se apaga y la web lo ve sin conexión', async () => {
    await pc.stop();
    await expect(deviceStatus).toContainText('Sin conexión');
  });

  await phone.close?.();

  await test.step('cerrar sesión', async () => {
    await signOut(page);
  });
});

async function signOut(page: Page) {
  await page.getByRole('button', { name: /^Cuenta:/ }).click();
  await page.getByRole('button', { name: 'Cerrar sesión' }).click();
  await expect(page.getByRole('heading', { name: 'Hola de nuevo' })).toBeVisible();
}

async function getCode(page: Page): Promise<string> {
  await page.getByRole('button', { name: /^Obtener (otro )?código$/ }).click();
  const code = page.getByTestId('pairing-code');
  await expect(code).toHaveText(/^[A-Z0-9]{4}-[A-Z0-9]{4}$/);
  return (await code.textContent()) ?? '';
}

async function loginAsMobile(request: APIRequestContext, email: string): Promise<string> {
  const response = await request.post('/api/auth/login', { data: { email, password: PASSWORD, client: 'Mobile' } });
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
