import { formatPairingCode } from '../lib/format';

/** Código de emparejamiento grande y con halo. Los lectores de pantalla lo leen carácter a carácter. */
export function CodeDisplay({ code }: { code: string }) {
  const formatted = formatPairingCode(code);

  return (
    <p className="whitespace-nowrap font-mono text-[2.1rem] font-medium leading-none tracking-[0.1em] text-sui-glow tabular-nums sui-text-halo sm:text-[2.6rem]">
      <span aria-hidden data-testid="pairing-code">
        {formatted}
      </span>
      <span className="sr-only">Código: {formatted.split('').join(' ')}</span>
    </p>
  );
}
