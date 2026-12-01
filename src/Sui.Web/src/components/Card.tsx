import { useId } from 'react';
import type { ReactNode } from 'react';

interface CardProps {
  title?: string;
  icon?: ReactNode;
  actions?: ReactNode;
  className?: string;
  children: ReactNode;
}

/** Superficie orgánica y silenciosa: moss-950, borde fino moss-700, esquinas generosas. */
export function Card({ title, icon, actions, className = '', children }: CardProps) {
  const titleId = useId();

  return (
    <section
      aria-labelledby={title ? titleId : undefined}
      className={`sui-enter rounded-[18px] border border-sui-moss-700 bg-sui-moss-950 p-5 sm:p-6 ${className}`}
    >
      {title && (
        <header className="mb-5 flex items-center justify-between gap-3">
          <h2 id={titleId} className="flex items-center gap-2 text-sm font-medium tracking-wide text-sui-text-muted">
            {icon}
            {title}
          </h2>
          {actions}
        </header>
      )}
      {children}
    </section>
  );
}
