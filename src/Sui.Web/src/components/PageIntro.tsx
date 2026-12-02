import type { ReactNode } from 'react';
import { Eyebrow } from './SectionHeader';

/** Entrada de una página pública: titular enorme y centrado, como en la plantilla de referencia. */
export function PageIntro({ eyebrow, title, lead }: { eyebrow: string; title: ReactNode; lead?: ReactNode }) {
  return (
    <header className="sui-container pb-14 pt-16 text-center sm:pb-20 sm:pt-24">
      <Eyebrow>{eyebrow}</Eyebrow>
      <h1 className="mx-auto max-w-4xl text-[clamp(2.5rem,7vw,5.75rem)] font-extrabold leading-[0.98] tracking-[-0.045em] text-sui-text">
        {title}
      </h1>
      {lead && <p className="mx-auto mt-6 max-w-2xl text-base leading-relaxed text-sui-text-muted sm:text-lg">{lead}</p>}
    </header>
  );
}

/** Título de una página del panel: alineado a la izquierda y más contenido. */
export function PanelTitle({ eyebrow, title, lead }: { eyebrow: string; title: ReactNode; lead?: ReactNode }) {
  return (
    <header>
      <Eyebrow>{eyebrow}</Eyebrow>
      <h1 className="text-[clamp(2.5rem,6vw,4.5rem)] font-extrabold leading-[0.98] tracking-[-0.045em] text-sui-text">{title}</h1>
      {lead && (
        <p className="mt-4 max-w-2xl text-base leading-relaxed text-sui-text-muted" data-testid="panel-lead">
          {lead}
        </p>
      )}
    </header>
  );
}
