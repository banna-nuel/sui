import type { ReactNode } from 'react';

/** Tarjeta breve con icono, título y una o dos líneas. */
export function FeatureCard({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return (
    <article className="flex h-full flex-col rounded-[18px] border border-sui-moss-700 bg-sui-moss-950 p-6">
      <span className="grid size-11 place-items-center rounded-full border border-sui-moss-700 bg-sui-moss-900 text-sui-lime-300">
        {icon}
      </span>
      <h3 className="mt-6 text-lg font-semibold tracking-[-0.01em] text-sui-text">{title}</h3>
      <p className="mt-2 text-sm leading-relaxed text-sui-text-muted">{children}</p>
    </article>
  );
}
