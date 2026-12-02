import { useId } from 'react';
import type { ReactNode } from 'react';
import { Check, Lock } from 'lucide-react';
import type { StepState } from '../lib/guide';

const BADGES: Record<StepState, { label: string; className: string }> = {
  done: { label: 'Hecho', className: 'border-sui-lime-300/40 bg-sui-lime-300/10 text-sui-lime-300' },
  current: { label: 'Ahora', className: 'border-sui-lime-300 bg-sui-lime-300 text-sui-black' },
  pending: { label: 'Pendiente', className: 'border-sui-moss-700 text-sui-text-muted' },
  locked: { label: 'Próximamente', className: 'border-sui-cream/30 bg-sui-cream/10 text-sui-cream' },
};

interface StepCardProps {
  number: number;
  title: string;
  description: ReactNode;
  /** Sin estado: paso informativo (por ejemplo, en Inicio). */
  state?: StepState;
  children?: ReactNode;
}

/**
 * Paso numerado. El estado se ve siempre con texto (Hecho, Ahora, Pendiente, Próximamente),
 * nunca solo con color. Solo el paso actual lleva borde lima.
 */
export function StepCard({ number, title, description, state, children }: StepCardProps) {
  const titleId = useId();
  const badge = state ? BADGES[state] : null;
  const isCurrent = state === 'current';
  const isMuted = state === 'pending' || state === 'locked';

  return (
    <article
      aria-labelledby={titleId}
      data-testid={`step-${number}`}
      data-state={state ?? 'info'}
      className={`sui-enter flex h-full flex-col rounded-[18px] border p-5 sm:p-6 ${
        isCurrent ? 'border-sui-lime-300/50 bg-sui-moss-950' : 'border-sui-moss-700 bg-sui-moss-950/80'
      }`}
    >
      <div className="flex items-start gap-4">
        <span
          aria-hidden="true"
          className={`grid size-10 shrink-0 place-items-center rounded-full font-mono text-sm ${
            state === 'done'
              ? 'bg-sui-lime-300 text-sui-black'
              : isCurrent
                ? 'border border-sui-lime-300 text-sui-lime-300'
                : 'border border-sui-moss-700 text-sui-text-muted'
          }`}
        >
          {state === 'done' ? (
            <Check className="size-4" strokeWidth={2} />
          ) : state === 'locked' ? (
            <Lock className="size-4" strokeWidth={1.75} />
          ) : (
            number
          )}
        </span>
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
            <h3 id={titleId} className={`text-lg font-semibold tracking-[-0.01em] ${isMuted ? 'text-sui-text-muted' : 'text-sui-text'}`}>
              <span className="sr-only">Paso {number}: </span>
              {title}
            </h3>
            {badge && (
              <span className={`inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-medium ${badge.className}`}>
                {badge.label}
              </span>
            )}
          </div>
          <p className="mt-1.5 text-sm leading-relaxed text-sui-text-muted">{description}</p>
        </div>
      </div>
      {children && <div className="mt-6 sm:pl-14">{children}</div>}
    </article>
  );
}
