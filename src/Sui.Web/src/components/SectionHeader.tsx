import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { ArrowRight } from 'lucide-react';

/** Acento tipográfico: Instrument Serif en cursiva (crema; lima solo en la entrada de Inicio). */
export function Accent({ children, tone = 'cream' }: { children: ReactNode; tone?: 'cream' | 'lime' }) {
  return (
    <span className={`font-serif font-normal italic tracking-normal ${tone === 'lime' ? 'text-sui-lime-300' : 'text-sui-cream'}`}>
      {children}
    </span>
  );
}

/** Etiqueta pequeña en mayúsculas sobre un titular. */
export function Eyebrow({ children }: { children: ReactNode }) {
  return <p className="mb-4 text-xs font-medium uppercase tracking-[0.16em] text-sui-text-muted">{children}</p>;
}

interface SectionHeaderProps {
  id: string;
  eyebrow?: string;
  title: ReactNode;
  link?: { to: string; label: string; ariaLabel?: string };
}

/** Titular de sección grueso y, a la derecha, el enlace "Ver todo" en cursiva. */
export function SectionHeader({ id, eyebrow, title, link }: SectionHeaderProps) {
  return (
    <div className="flex flex-wrap items-end justify-between gap-x-8 gap-y-4">
      <div className="min-w-0">
        {eyebrow && <Eyebrow>{eyebrow}</Eyebrow>}
        <h2 id={id} className="max-w-3xl text-[clamp(2rem,4.6vw,3.75rem)] font-bold leading-[1.02] tracking-[-0.035em] text-sui-text">
          {title}
        </h2>
      </div>
      {link && (
        <Link
          to={link.to}
          aria-label={link.ariaLabel}
          className="sui-focus group inline-flex items-center gap-1.5 rounded font-serif text-xl italic text-sui-lime-300 underline-offset-4 hover:underline"
        >
          {link.label}
          <ArrowRight className="size-4 transition-transform duration-200 group-hover:translate-x-0.5" strokeWidth={1.75} aria-hidden />
        </Link>
      )}
    </div>
  );
}
