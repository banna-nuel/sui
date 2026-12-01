import { useMemo } from 'react';
import { buildQrMatrix, QR_QUIET_ZONE, qrModulesPath } from '../lib/qr';

/**
 * QR fiable antes que bonito: módulos negros y cuadrados sobre una ficha crema, zona de silencio
 * de 4 módulos y corrección de errores media. Solo la ficha tiene esquinas redondeadas y halo.
 */
export function QrTile({ value, size = 208 }: { value: string; size?: number }) {
  const matrix = useMemo(() => buildQrMatrix(value), [value]);
  const total = matrix.size + QR_QUIET_ZONE * 2;

  return (
    <div
      className="shrink-0 overflow-hidden rounded-2xl bg-sui-cream shadow-[0_0_36px_-10px_rgb(216_232_40/0.5)] ring-1 ring-sui-glow/30"
      style={{ width: size, height: size }}
    >
      <svg
        role="img"
        aria-label="Código QR para emparejar el celular"
        data-testid="pairing-qr"
        viewBox={`0 0 ${total} ${total}`}
        width={size}
        height={size}
        shapeRendering="crispEdges"
      >
        <rect width={total} height={total} fill="#F8E8A8" />
        <path d={qrModulesPath(matrix)} fill="#000000" />
      </svg>
    </div>
  );
}
