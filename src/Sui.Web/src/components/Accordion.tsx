import { useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { ChevronDown } from 'lucide-react';

export interface AccordionItem {
  id: string;
  question: string;
  answer: ReactNode;
}

/**
 * Preguntas y respuestas. Cada pregunta es un botón con aria-expanded y aria-controls
 * (Tab para moverse, Enter o Espacio para abrir y cerrar). Varias pueden estar abiertas.
 */
export function Accordion({ items, initiallyOpen }: { items: AccordionItem[]; initiallyOpen?: string }) {
  const [open, setOpen] = useState<ReadonlySet<string>>(() => new Set(initiallyOpen ? [initiallyOpen] : []));

  // Un enlace a otra pregunta estando ya en la página (/ayuda#otra) también la abre.
  useEffect(() => {
    if (initiallyOpen) {
      setOpen((current) => (current.has(initiallyOpen) ? current : new Set([...current, initiallyOpen])));
    }
  }, [initiallyOpen]);

  const toggle = (id: string) =>
    setOpen((current) => {
      const next = new Set(current);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });

  return (
    <div className="divide-y divide-sui-moss-800 border-y border-sui-moss-800">
      {items.map((item) => {
        const expanded = open.has(item.id);
        return (
          <div key={item.id} id={item.id} className="scroll-mt-6">
            <h3>
              <button
                type="button"
                id={`${item.id}-pregunta`}
                aria-expanded={expanded}
                aria-controls={`${item.id}-respuesta`}
                onClick={() => toggle(item.id)}
                className="sui-focus flex w-full items-center justify-between gap-6 rounded-lg py-5 text-left text-base font-medium text-sui-text transition-colors hover:text-sui-lime-300 sm:text-lg"
              >
                {item.question}
                <ChevronDown
                  className={`size-5 shrink-0 text-sui-lime-300 transition-transform duration-200 ${expanded ? 'rotate-180' : ''}`}
                  strokeWidth={1.75}
                  aria-hidden
                />
              </button>
            </h3>
            <div
              id={`${item.id}-respuesta`}
              hidden={!expanded}
              className="flex max-w-2xl flex-col gap-3 pb-6 text-sm leading-relaxed text-sui-text-muted sm:text-base"
            >
              {item.answer}
            </div>
          </div>
        );
      })}
    </div>
  );
}
