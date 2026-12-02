import markUrl from '../../../../assets/brand/sui-mark.svg';

/*
 * Logo de Sui. Un único componente y un único origen: assets/brand/sui-mark.svg.
 * Para cambiar el logo de toda la web basta con reemplazar ese archivo
 * (y, para favicon e iconos de Android, ejecutar `npm run assets`).
 */

export function LogoMark({ size = 28 }: { size?: number }) {
  return (
    <img src={markUrl} width={size} height={size} alt="" aria-hidden="true" draggable={false} className="shrink-0" />
  );
}

/** Marca + "sui" en minúsculas, en Instrument Serif. */
export function Logo({ size = 30 }: { size?: number }) {
  return (
    <span className="inline-flex items-center gap-2">
      <LogoMark size={size} />
      <span className="font-serif leading-none tracking-wide text-sui-text" style={{ fontSize: size }}>
        sui
      </span>
    </span>
  );
}
