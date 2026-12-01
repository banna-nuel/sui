import QRCode from 'qrcode';

/** Zona de silencio alrededor del QR, en módulos. El estándar pide al menos 4. */
export const QR_QUIET_ZONE = 4;

export interface QrMatrix {
  /** Módulos por lado, sin contar la zona de silencio. */
  size: number;
  isDark: (x: number, y: number) => boolean;
}

/** Matriz del QR con corrección de errores media (nivel M). */
export function buildQrMatrix(text: string): QrMatrix {
  const { modules } = QRCode.create(text, { errorCorrectionLevel: 'M' });
  return {
    size: modules.size,
    isDark: (x, y) => Boolean(modules.get(y, x)),
  };
}

/** Trazado SVG de los módulos oscuros, ya desplazado por la zona de silencio. Módulos cuadrados. */
export function qrModulesPath(matrix: QrMatrix): string {
  const parts: string[] = [];
  for (let y = 0; y < matrix.size; y++) {
    for (let x = 0; x < matrix.size; x++) {
      if (matrix.isDark(x, y)) {
        parts.push(`M${x + QR_QUIET_ZONE} ${y + QR_QUIET_ZONE}h1v1h-1z`);
      }
    }
  }

  return parts.join('');
}
