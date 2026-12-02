import { Link } from 'react-router';
import { useAuth } from '../auth/AuthProvider';

interface FooterLink {
  to: string;
  label: string;
}

/**
 * Pie de página: una frase, enlaces pequeños en dos columnas y, en las páginas públicas,
 * el nombre "sui" enorme en Instrument Serif, recortado por abajo. En el panel, versión compacta.
 */
export function WordmarkFooter({ compact = false }: { compact?: boolean }) {
  const { status } = useAuth();
  const account: FooterLink[] =
    status === 'authenticated'
      ? [
          { to: '/panel', label: 'Panel' },
          { to: '/panel/actividad', label: 'Actividad' },
        ]
      : [
          { to: '/login', label: 'Iniciar sesión' },
          { to: '/registro', label: 'Crear cuenta' },
        ];

  return (
    <footer className="relative overflow-hidden border-t border-sui-moss-800">
      <div className={`sui-container flex flex-col gap-8 md:flex-row md:items-start md:justify-between ${compact ? 'py-10' : 'pt-14'}`}>
        <p className="max-w-xs text-sm leading-relaxed text-sui-text-muted">
          Sui conecta tu celular con tu PC. Aquí solo contamos lo que ya funciona; lo demás va marcado como{' '}
          <span className="font-serif text-base italic text-sui-cream">Próximamente</span>.
        </p>
        <nav aria-label="Pie de página" className="grid grid-cols-2 gap-x-16 text-sm">
          <FooterColumn
            title="Sui"
            links={[
              { to: '/', label: 'Inicio' },
              { to: '/seguridad', label: 'Seguridad' },
              { to: '/ayuda', label: 'Ayuda' },
            ]}
          />
          <FooterColumn title="Cuenta" links={account} />
        </nav>
      </div>
      {!compact && (
        <p
          aria-hidden="true"
          className="sui-container pointer-events-none mt-10 select-none font-serif text-[clamp(9rem,40vw,34rem)] leading-[0.78] tracking-[-0.03em] text-sui-text -mb-[0.16em]"
        >
          sui
        </p>
      )}
    </footer>
  );
}

function FooterColumn({ title, links }: { title: string; links: FooterLink[] }) {
  return (
    <div>
      <p className="mb-3 text-xs font-medium uppercase tracking-[0.16em] text-sui-text-muted">{title}</p>
      <ul className="flex flex-col gap-1">
        {links.map((link) => (
          <li key={link.to}>
            <Link to={link.to} className="sui-focus inline-flex min-h-8 items-center rounded text-sui-text transition-colors hover:text-sui-lime-300">
              {link.label}
            </Link>
          </li>
        ))}
      </ul>
    </div>
  );
}
