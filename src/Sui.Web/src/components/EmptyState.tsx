import type { ReactNode } from 'react';

interface EmptyStateProps {
  icon: ReactNode;
  title: string;
  children?: ReactNode;
  actions?: ReactNode;
  as?: 'h1' | 'h2' | 'h3';
  testId?: string;
}

/** Estado vacío o de error: icono, título, explicación y acciones claras. */
export function EmptyState({ icon, title, children, actions, as: Heading = 'h2', testId }: EmptyStateProps) {
  return (
    <div className="flex flex-col items-start gap-4" data-testid={testId}>
      <span className="grid size-12 place-items-center rounded-full border border-sui-moss-700 bg-sui-moss-900">{icon}</span>
      <Heading className="text-2xl font-bold tracking-[-0.025em] text-sui-text sm:text-3xl">{title}</Heading>
      {children && <div className="flex max-w-md flex-col gap-3 text-sm leading-relaxed text-sui-text-muted">{children}</div>}
      {actions && <div className="mt-2 flex flex-wrap gap-3">{actions}</div>}
    </div>
  );
}
