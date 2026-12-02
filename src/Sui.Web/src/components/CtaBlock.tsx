import { useId } from 'react';
import type { ReactNode } from 'react';

/**
 * Bloque grande de llamada a la acción, casi al final de la página: crema plana, titular en
 * Instrument Serif cursiva y una sola acción oscura.
 */
export function CtaBlock({ title, text, action }: { title: string; text: string; action: ReactNode }) {
  const titleId = useId();

  return (
    <section aria-labelledby={titleId} className="rounded-[28px] bg-sui-cream px-6 py-14 text-center text-sui-black sm:px-12 sm:py-20">
      <h2 id={titleId} className="mx-auto max-w-3xl font-serif text-[clamp(2.25rem,5.5vw,4.25rem)] italic leading-[1.02]">
        {title}
      </h2>
      <p className="mx-auto mt-4 max-w-xl text-base leading-relaxed text-sui-black/75">{text}</p>
      <div className="mt-8 flex flex-wrap justify-center gap-3">{action}</div>
    </section>
  );
}
