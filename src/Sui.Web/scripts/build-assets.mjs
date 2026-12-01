// Genera los recursos de marca e imagen a partir de los SVG de assets/brand y de tulipan-verde.png.
// Usa el Microsoft Edge instalado (Playwright, channel "msedge"): no descarga navegadores.
//
//   npm run assets
//
// Salidas:
//   assets/brand/      sui-favicon.ico y PNG del icono Android (432 y 1024).
//   public/            favicon.svg, favicon.ico, sui-mark.svg, sui-logo-horizontal.svg.
//   src/assets/        tulipan-hero.webp (héroe del login, optimizado).
//   reportes/capturas/ vistas del logo a 16, 32, 64 y 512 px.
import { chromium } from '@playwright/test';
import { copyFileSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const webRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const repoRoot = resolve(webRoot, '..', '..');
const brandDir = join(repoRoot, 'assets', 'brand');
const publicDir = join(webRoot, 'public');
const captureDir = join(repoRoot, 'reportes', 'capturas');

const readSvg = (name) => readFileSync(join(brandDir, name), 'utf8');

async function main() {
  for (const dir of [publicDir, captureDir, join(brandDir, 'android'), join(webRoot, 'src', 'assets')]) {
    mkdirSync(dir, { recursive: true });
  }

  const browser = await chromium.launch({ channel: 'msedge' });
  const page = await browser.newPage();

  try {
    writeFileSync(join(brandDir, 'sui-logo-horizontal.svg'), buildHorizontalLogo(readSvg('sui-mark.svg')));
    const markSvg = readSvg('sui-mark.svg');
    const faviconSvg = readSvg('sui-favicon.svg');

    // Favicon .ico con PNG de 16, 32 y 48 px dentro.
    const faviconPngs = [];
    for (const size of [16, 32, 48]) {
      faviconPngs.push({ size, png: await renderSvg(page, faviconSvg, size, size) });
    }
    writeFileSync(join(brandDir, 'sui-favicon.ico'), buildIco(faviconPngs));

    // Icono Android: primer plano adaptativo (marca dentro de la zona segura) y versión con fondo negro.
    for (const size of [432, 1024]) {
      const foreground = await renderAdaptiveForeground(page, markSvg, size);
      writeFileSync(join(brandDir, 'android', `ic_launcher_foreground_${size}.png`), foreground);
      const full = await renderAdaptiveForeground(page, markSvg, size, '#000000');
      writeFileSync(join(brandDir, 'android', `ic_launcher_${size}.png`), full);
    }

    // Vistas de legibilidad sobre negro.
    for (const size of [16, 32, 64, 512]) {
      const svg = size <= 32 ? faviconSvg : markSvg;
      writeFileSync(join(captureDir, `02-logo-${size}px.png`), await renderSvg(page, svg, size, size, '#000000'));
    }
    writeFileSync(
      join(captureDir, '02-logo-horizontal.png'),
      await renderSvg(page, readSvg('sui-logo-horizontal.svg'), 480, 160, '#000000'),
    );

    // Variantes del logo para elegir (assets/brand/variantes): vistas a 16, 64 y 512 px sobre negro.
    for (const [name, file] of [['variante-1', 'sui-variante-1-petalos.svg'], ['variante-2', 'sui-variante-2-trazo.svg']]) {
      const svg = readFileSync(join(brandDir, 'variantes', file), 'utf8');
      for (const size of [16, 64, 512]) {
        writeFileSync(join(captureDir, `03-logo-${name}-${size}px.png`), await renderSvg(page, svg, size, size, '#000000'));
      }
    }

    // Héroe del login: WebP redimensionado.
    const heroPng = readFileSync(join(repoRoot, 'tulipan-verde.png'));
    const webp = await toWebp(page, heroPng, 1000, 0.8);
    writeFileSync(join(webRoot, 'src', 'assets', 'tulipan-hero.webp'), webp);

    // Lo que usa la web.
    copyFileSync(join(brandDir, 'sui-favicon.svg'), join(publicDir, 'favicon.svg'));
    copyFileSync(join(brandDir, 'sui-favicon.ico'), join(publicDir, 'favicon.ico'));
    copyFileSync(join(brandDir, 'sui-mark.svg'), join(publicDir, 'sui-mark.svg'));
    copyFileSync(join(brandDir, 'sui-logo-horizontal.svg'), join(publicDir, 'sui-logo-horizontal.svg'));

    console.log('Recursos generados.');
  } finally {
    await browser.close();
  }
}

/** Dibuja un SVG a un tamaño exacto y devuelve un PNG (fondo transparente salvo que se indique uno). */
async function renderSvg(page, svg, width, height, background) {
  await page.setViewportSize({ width, height });
  await page.setContent(`<!doctype html><html><body style="margin:0;background:${background ?? 'transparent'}">
    <div style="width:${width}px;height:${height}px">${sizedSvg(svg, width, height)}</div></body></html>`);
  await page.evaluate(() => document.fonts.ready);
  return page.locator('div').first().screenshot({ omitBackground: !background });
}

/** Marca centrada ocupando el 56 % del lienzo: queda dentro del círculo seguro de 66/108. */
async function renderAdaptiveForeground(page, svg, size, background) {
  const markSize = Math.round(size * 0.56);
  await page.setViewportSize({ width: size, height: size });
  await page.setContent(`<!doctype html><html><body style="margin:0">
    <div style="width:${size}px;height:${size}px;display:grid;place-items:center;background:${background ?? 'transparent'}">
      <div style="width:${markSize}px;height:${markSize}px">${sizedSvg(svg, markSize, markSize)}</div>
    </div></body></html>`);
  return page.locator('body > div').screenshot({ omitBackground: !background });
}

/**
 * Logo horizontal: la marca y "sui" en Instrument Serif. La fuente va incrustada (solo latín)
 * para que el SVG se vea igual en cualquier equipo, tenga o no la fuente instalada.
 */
function buildHorizontalLogo(markSvg) {
  const fontFile = join(webRoot, 'node_modules', '@fontsource', 'instrument-serif', 'files',
    'instrument-serif-latin-400-normal.woff2');
  const font = readFileSync(fontFile).toString('base64');
  const markInner = markSvg.replace(/^[\s\S]*?<svg[^>]*>/, '').replace(/<\/svg>\s*$/, '');

  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 108 40" width="108" height="40" role="img" aria-label="sui">
  <style>@font-face{font-family:"Instrument Serif";src:url(data:font/woff2;base64,${font}) format("woff2");}</style>
  <svg x="0" y="4" width="32" height="32" viewBox="0 0 32 32">${markInner}</svg>
  <text x="40" y="30" font-family="'Instrument Serif', serif" font-size="32" fill="#EEF2D2" letter-spacing="0.5">sui</text>
</svg>
`;
}

function sizedSvg(svg, width, height) {
  return svg.replace(/width="[^"]*"/, `width="${width}"`).replace(/height="[^"]*"/, `height="${height}"`);
}

/** Convierte un PNG a WebP con el codificador del navegador. */
async function toWebp(page, pngBuffer, maxWidth, quality) {
  const dataUrl = `data:image/png;base64,${pngBuffer.toString('base64')}`;
  const base64 = await page.evaluate(async ({ src, maxWidth, quality }) => {
    const image = new Image();
    image.src = src;
    await image.decode();
    const scale = Math.min(1, maxWidth / image.naturalWidth);
    const canvas = document.createElement('canvas');
    canvas.width = Math.round(image.naturalWidth * scale);
    canvas.height = Math.round(image.naturalHeight * scale);
    canvas.getContext('2d').drawImage(image, 0, 0, canvas.width, canvas.height);
    return canvas.toDataURL('image/webp', quality).split(',')[1];
  }, { src: dataUrl, maxWidth, quality });
  return Buffer.from(base64, 'base64');
}

/** Formato ICO con imágenes PNG dentro (válido desde Windows Vista). */
function buildIco(images) {
  const header = Buffer.alloc(6);
  header.writeUInt16LE(0, 0);
  header.writeUInt16LE(1, 2);
  header.writeUInt16LE(images.length, 4);

  const entries = [];
  let offset = 6 + 16 * images.length;
  for (const { size, png } of images) {
    const entry = Buffer.alloc(16);
    entry.writeUInt8(size >= 256 ? 0 : size, 0);
    entry.writeUInt8(size >= 256 ? 0 : size, 1);
    entry.writeUInt16LE(1, 4);
    entry.writeUInt16LE(32, 6);
    entry.writeUInt32LE(png.length, 8);
    entry.writeUInt32LE(offset, 12);
    entries.push(entry);
    offset += png.length;
  }

  return Buffer.concat([header, ...entries, ...images.map((image) => image.png)]);
}

await main();
