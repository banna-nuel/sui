import jsQR from 'jsqr';
import { describe, expect, it } from 'vitest';
import { buildQrMatrix, QR_QUIET_ZONE, qrModulesPath } from './qr';

/** Dibuja el QR píxel a píxel con los mismos colores de QrTile: módulos negros sobre crema. */
function rasterize(text: string, pixelsPerModule = 6) {
  const matrix = buildQrMatrix(text);
  const modules = matrix.size + QR_QUIET_ZONE * 2;
  const size = modules * pixelsPerModule;
  const pixels = new Uint8ClampedArray(size * size * 4);

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const moduleX = Math.floor(x / pixelsPerModule) - QR_QUIET_ZONE;
      const moduleY = Math.floor(y / pixelsPerModule) - QR_QUIET_ZONE;
      const inside = moduleX >= 0 && moduleY >= 0 && moduleX < matrix.size && moduleY < matrix.size;
      const dark = inside && matrix.isDark(moduleX, moduleY);
      const offset = (y * size + x) * 4;
      pixels.set(dark ? [0, 0, 0, 255] : [248, 232, 168, 255], offset);
    }
  }

  return { pixels, size };
}

describe('QR de emparejamiento', () => {
  it('se decodifica y devuelve exactamente el enlace sui://pair', () => {
    const payload = 'sui://pair?c=ABCD2345';
    const { pixels, size } = rasterize(payload);

    expect(jsQR(pixels, size, size)?.data).toBe(payload);
  });

  it('funciona con muchos códigos distintos del alfabeto real', () => {
    const alphabet = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
    for (let i = 0; i < 25; i++) {
      const code = Array.from({ length: 8 }, () => alphabet[Math.floor(Math.random() * alphabet.length)]).join('');
      const payload = `sui://pair?c=${code}`;
      const { pixels, size } = rasterize(payload, 4);

      expect(jsQR(pixels, size, size)?.data).toBe(payload);
    }
  });

  it('deja una zona de silencio de al menos 4 módulos', () => {
    const path = qrModulesPath(buildQrMatrix('sui://pair?c=ABCD2345'));
    const coordinates = [...path.matchAll(/M(\d+) (\d+)/g)].flatMap((match) => [Number(match[1]), Number(match[2])]);

    expect(QR_QUIET_ZONE).toBeGreaterThanOrEqual(4);
    expect(Math.min(...coordinates)).toBe(QR_QUIET_ZONE);
  });
});
