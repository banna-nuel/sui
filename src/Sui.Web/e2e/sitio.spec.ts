import { expect, test } from '@playwright/test';
import { capture, expectAccessible } from './helpers';

test('sitio público: navegación con píldoras, ayuda con teclado, accesos sin sesión y 404', async ({ page }, testInfo) => {
  const nav = page.getByRole('navigation', { name: 'Principal' });
  const main = page.getByRole('main');

  await test.step('Inicio sin sesión: crear cuenta o iniciar sesión, y nada que no exista aún sin marcar', async () => {
    await page.goto('/');
    await expect(page.getByRole('heading', { level: 1 })).toContainText('a un mensaje de distancia');
    await expect(nav.getByRole('link', { name: 'Inicio' })).toHaveAttribute('aria-current', 'page');
    await expect(main.getByRole('link', { name: 'Crear cuenta' }).first()).toBeVisible();
    await expect(main.getByRole('link', { name: 'Iniciar sesión' })).toBeVisible();
    await expect(main.getByTestId('step-3')).toContainText('Próximamente');
    await expect(main.getByTestId('status-list')).toContainText('Chat con tu PC');
    await expectAccessible(page, testInfo, 'Inicio');
    await capture(page, testInfo, 'inicio');
  });

  await test.step('Seguridad desde la píldora', async () => {
    await nav.getByRole('link', { name: 'Seguridad' }).click();
    await expect(page).toHaveURL(/\/seguridad$/);
    await expect(nav.getByRole('link', { name: 'Seguridad' })).toHaveAttribute('aria-current', 'page');
    await expect(nav.getByRole('link', { name: 'Inicio' })).not.toHaveAttribute('aria-current', 'page');
    await expect(page.getByRole('heading', { level: 1 })).toContainText('protege');
    await expectAccessible(page, testInfo, 'Seguridad');
    await capture(page, testInfo, 'seguridad');
  });

  await test.step('Ayuda: el acordeón se abre y se cierra con el teclado', async () => {
    await nav.getByRole('link', { name: 'Ayuda' }).click();
    await expect(page).toHaveURL(/\/ayuda$/);
    const question = page.getByRole('button', { name: '¿Qué significa "Sin conexión"?' });
    await expect(question).toHaveAttribute('aria-expanded', 'false');
    await question.focus();
    await page.keyboard.press('Enter');
    await expect(question).toHaveAttribute('aria-expanded', 'true');
    await expect(page.locator('#sin-conexion-respuesta')).toContainText('el agente está cerrado');
    await page.keyboard.press('Space');
    await expect(question).toHaveAttribute('aria-expanded', 'false');
    await expectAccessible(page, testInfo, 'Ayuda');
    await capture(page, testInfo, 'ayuda');
  });

  await test.step('Un enlace a una pregunta la abre: /ayuda#vincular', async () => {
    await page.goto('/ayuda#vincular');
    await expect(page.getByRole('button', { name: '¿Cómo vinculo mi PC?' })).toHaveAttribute('aria-expanded', 'true');
  });

  await test.step('El panel sin sesión lleva al login y recuerda volver', async () => {
    await page.goto('/panel/actividad');
    await expect(page).toHaveURL(/\/login\?volver=%2Fpanel%2Factividad$/);
    await expect(page.getByRole('heading', { name: 'Hola de nuevo' })).toBeVisible();
    await expectAccessible(page, testInfo, 'Login');
    await capture(page, testInfo, 'login');

    await page.getByRole('link', { name: 'Crear cuenta' }).click();
    await expect(page.getByRole('heading', { name: 'Crea tu cuenta' })).toBeVisible();
    await expectAccessible(page, testInfo, 'Registro');
    await capture(page, testInfo, 'registro');

    // El logo vuelve a Inicio.
    await page.getByRole('link', { name: 'Sui, volver al inicio' }).click();
    await expect(page).toHaveURL(/\/$/);
  });

  await test.step('404 sobria con enlace de vuelta', async () => {
    await page.goto('/esta-pagina-no-existe');
    await expect(page.getByRole('heading', { name: 'No encontramos esta página' })).toBeVisible();
    await expectAccessible(page, testInfo, '404');
    await capture(page, testInfo, '404');
    await page.getByRole('main').getByRole('link', { name: 'Volver al inicio' }).click();
    await expect(page).toHaveURL(/\/$/);
  });

  await test.step('/emparejar con un código válido', async () => {
    await page.goto('/emparejar?c=abcd2345');
    await expect(page.getByRole('heading', { name: 'Abre la app de Sui en tu celular' })).toBeVisible();
    await expectAccessible(page, testInfo, 'Emparejar');
  });
});
