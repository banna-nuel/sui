import { useId } from 'react';

/** Silueta del capullo de tulipán (misma forma que assets/brand/sui-mark.svg). */
const BUD_PATH =
  'M10.6 7.6C9 11.4 8.8 16.4 10.1 20.3C11.3 23.8 13.5 26 16 26C18.5 26 20.7 23.8 21.9 20.3C23.2 16.4 23 11.4 21.4 7.6C20.6 9.6 19.5 11.3 18.2 12.4C18 9.4 17.3 6.4 16 3.6C14.7 6.4 14 9.4 13.8 12.4C12.5 11.3 11.4 9.6 10.6 7.6Z';

export function LogoMark({ size = 28, halo = true }: { size?: number; halo?: boolean }) {
  const id = useId();

  return (
    <svg viewBox="0 0 32 32" width={size} height={size} aria-hidden focusable="false">
      <defs>
        <radialGradient id={`${id}-halo`} cx="50%" cy="54%" r="50%">
          <stop offset="0" stopColor="#D8E828" stopOpacity="0.22" />
          <stop offset="1" stopColor="#D8E828" stopOpacity="0" />
        </radialGradient>
        <linearGradient id={`${id}-bud`} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="#D8E828" />
          <stop offset="1" stopColor="#A9BD2C" />
        </linearGradient>
      </defs>
      {halo && <circle cx="16" cy="16" r="16" fill={`url(#${id}-halo)`} />}
      <path d={BUD_PATH} fill={`url(#${id}-bud)`} />
    </svg>
  );
}

/** Marca + "sui" en minúsculas, en Instrument Serif. */
export function Logo() {
  return (
    <span className="inline-flex items-center gap-2">
      <LogoMark size={30} />
      <span className="font-serif text-[30px] leading-none tracking-wide text-sui-text">sui</span>
    </span>
  );
}
