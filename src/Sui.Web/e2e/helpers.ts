import AxeBuilder from '@axe-core/playwright';
import { expect } from '@playwright/test';
import type { Page, TestInfo } from '@playwright/test';

export const PASSWORD = 'contrasena-e2e-123';
const CAPTURES = '../../reportes/capturas';

/** Ancho del viewport del proyecto (1440, 834 o 390): da nombre a las capturas. */
export function viewportWidth(testInfo: TestInfo): number {
  return testInfo.project.use.viewport?.width ?? 0;
}

/** Captura de página completa: reportes/capturas/04-<nombre>-<ancho>.png. */
export async function capture(page: Page, testInfo: TestInfo, name: string) {
  // Las partículas y las entradas animadas no deben pillar la captura a medias.
  await page.waitForTimeout(400);
  await page.screenshot({ path: `${CAPTURES}/04-${name}-${viewportWidth(testInfo)}.png`, fullPage: true });
}

/**
 * Auditoría automática de accesibilidad (WCAG 2.x A y AA) con axe.
 * Falla con cualquier violación grave o crítica y adjunta el resto al informe.
 */
export async function expectAccessible(page: Page, testInfo: TestInfo, label: string) {
  // Las entradas animadas (opacidad de 0 a 1) falsean el contraste si axe mide a mitad de animación.
  // Se espera a que terminen todas las animaciones finitas (las infinitas, como el pulso, no cuentan).
  await page.waitForFunction(() =>
    document
      .getAnimations()
      .every((animation) => animation.effect?.getTiming().iterations === Infinity || animation.playState !== 'running'),
  );
  const results = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
    .analyze();
  const serious = results.violations.filter((violation) => violation.impact === 'serious' || violation.impact === 'critical');
  const minor = results.violations.filter((violation) => !serious.includes(violation));

  const summary = `${label}: ${serious.length} graves o críticas, ${minor.length} menores${minor.length ? ` (${minor.map((v) => `${v.id}/${v.impact}`).join(', ')})` : ''}`;
  testInfo.annotations.push({ type: 'axe', description: summary });
  console.log(`[axe ${testInfo.project.name}] ${summary}`);

  expect(
    serious.map((violation) => `${violation.id} (${violation.impact}): ${violation.nodes.slice(0, 3).map((node) => node.target.join(' ')).join(' | ')}`),
    `axe en ${label}`,
  ).toEqual([]);
}

export async function signOut(page: Page) {
  await page.getByRole('button', { name: /^Cuenta:/ }).click();
  await page.getByRole('button', { name: 'Cerrar sesión' }).click();
  await expect(page.getByRole('heading', { name: 'Hola de nuevo' })).toBeVisible();
}
