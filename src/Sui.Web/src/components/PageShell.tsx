import type { ReactNode } from 'react';
import { AmbientBackground } from './AmbientBackground';
import { SiteHeader } from './SiteHeader';
import type { HeaderNav } from './SiteHeader';
import { WordmarkFooter } from './WordmarkFooter';

interface PageShellProps {
  nav?: HeaderNav;
  footer?: 'wordmark' | 'compact';
  children: ReactNode;
}

/** Marco común de todas las páginas salvo login y registro: cabecera, contenido y pie. */
export function PageShell({ nav = 'public', footer = 'wordmark', children }: PageShellProps) {
  return (
    <div className="flex min-h-dvh flex-col">
      <a
        href="#contenido"
        className="sui-focus sr-only rounded-lg bg-sui-lime-300 px-4 py-2 text-sm font-medium text-sui-black focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-50"
      >
        Saltar al contenido
      </a>
      <AmbientBackground />
      <SiteHeader nav={nav} />
      <main id="contenido" tabIndex={-1} className="relative flex-1 outline-none">
        {children}
      </main>
      <WordmarkFooter compact={footer === 'compact'} />
    </div>
  );
}
