import type { ReactNode } from 'react';

export type StatusTone = 'online' | 'offline' | 'paused';

const TONES: Record<StatusTone, { dot: string; text: string }> = {
  online: { dot: 'bg-sui-glow sui-pulse', text: 'text-sui-glow' },
  offline: { dot: 'bg-sui-leaf-500', text: 'text-sui-text-muted' },
  paused: { dot: 'bg-sui-cream', text: 'text-sui-cream' },
};

/** Punto de color + texto. El estado nunca depende solo del color. */
export function StatusIndicator({ tone, label }: { tone: StatusTone; label: string }) {
  return (
    <span className="inline-flex items-center gap-2 text-sm">
      <span aria-hidden className={`size-2.5 shrink-0 rounded-full ${TONES[tone].dot}`} />
      <span className={TONES[tone].text}>{label}</span>
    </span>
  );
}

/** Insignia breve en tono crema (detalles cálidos). */
export function Badge({ children }: { children: ReactNode }) {
  return (
    <span className="inline-flex items-center gap-1.5 rounded-full border border-sui-cream/30 bg-sui-cream/10 px-2.5 py-0.5 text-xs text-sui-cream">
      {children}
    </span>
  );
}
