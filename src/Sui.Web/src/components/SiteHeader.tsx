import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { ChevronDown, CircleUser, LogOut } from 'lucide-react';
import { useAuth } from '../auth/AuthProvider';
import { fetchMe, queryKeys } from '../lib/queries';
import { ButtonLink } from './Button';
import { Logo } from './Logo';
import { NavPills } from './NavPills';
import type { NavItem } from './NavPills';

export const PUBLIC_NAV: NavItem[] = [
  { to: '/', label: 'Inicio' },
  { to: '/seguridad', label: 'Seguridad' },
  { to: '/ayuda', label: 'Ayuda' },
];

export const PANEL_NAV: NavItem[] = [
  { to: '/panel', label: 'Resumen' },
  { to: '/panel/actividad', label: 'Actividad' },
  { to: '/ayuda', label: 'Ayuda' },
];

export type HeaderNav = 'public' | 'panel';

/**
 * Cabecera común: logo (vuelve a Inicio), píldoras de navegación y, a la derecha, el acceso
 * (sin sesión) o "Ir al panel" y el menú de cuenta (con sesión).
 * Escritorio y tablet: una fila con las píldoras al centro. Móvil: las píldoras en una segunda fila.
 */
export function SiteHeader({ nav }: { nav: HeaderNav }) {
  const { status } = useAuth();

  return (
    <header className="relative z-10 border-b border-sui-moss-800">
      <div className="sui-container grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-2 py-3 md:grid-cols-[1fr_auto_1fr]">
        <Link to="/" aria-label="Sui, ir al inicio" className="sui-focus justify-self-start rounded-lg">
          <Logo />
        </Link>
        <div className="col-span-2 row-start-2 min-w-0 md:col-span-1 md:col-start-2 md:row-start-1">
          <NavPills items={nav === 'panel' ? PANEL_NAV : PUBLIC_NAV} label={nav === 'panel' ? 'Panel' : 'Principal'} />
        </div>
        <div className="col-start-2 row-start-1 flex items-center justify-end gap-2 md:col-start-3">
          {status === 'authenticated' ? (
            <>
              {nav === 'public' && (
                <ButtonLink to="/panel" variant="secondary" className="min-h-10">
                  Ir al panel
                </ButtonLink>
              )}
              <AccountMenu />
            </>
          ) : status === 'anonymous' ? (
            <>
              <Link
                to="/login"
                className="sui-focus inline-flex min-h-10 items-center whitespace-nowrap rounded-xl px-2 text-sm font-medium text-sui-text-muted transition-colors hover:text-sui-text sm:px-3"
              >
                Iniciar sesión
              </Link>
              <ButtonLink to="/registro" variant="secondary" className="min-h-10 whitespace-nowrap">
                Crear cuenta
              </ButtonLink>
            </>
          ) : null}
        </div>
      </div>
    </header>
  );
}

function AccountMenu() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const me = useQuery({ queryKey: queryKeys.me, queryFn: fetchMe });
  const email = me.data?.user.email ?? user?.email ?? '';
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) {
      return;
    }

    const closeOnOutsideClick = (event: MouseEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) {
        setOpen(false);
      }
    };
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false);
      }
    };

    document.addEventListener('mousedown', closeOnOutsideClick);
    document.addEventListener('keydown', closeOnEscape);
    return () => {
      document.removeEventListener('mousedown', closeOnOutsideClick);
      document.removeEventListener('keydown', closeOnEscape);
    };
  }, [open]);

  const signOut = async () => {
    await logout();
    navigate('/login', { replace: true });
  };

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        aria-expanded={open}
        aria-controls="account-menu"
        aria-label={`Cuenta: ${email}`}
        onClick={() => setOpen((current) => !current)}
        className="sui-focus flex min-h-10 items-center gap-2 rounded-xl px-2 text-sm text-sui-text-muted transition-colors hover:bg-sui-moss-900 hover:text-sui-text sm:px-3"
      >
        <CircleUser className="size-5" strokeWidth={1.5} aria-hidden />
        <span className="hidden max-w-[12rem] truncate lg:inline">{email}</span>
        <ChevronDown className="size-4" strokeWidth={1.75} aria-hidden />
      </button>
      {open && (
        <div
          id="account-menu"
          className="sui-enter absolute right-0 top-12 z-20 w-64 rounded-xl border border-sui-moss-700 bg-sui-moss-900 p-2 shadow-2xl shadow-black"
        >
          <p className="truncate px-3 py-2 text-xs text-sui-text-muted">{email}</p>
          <button
            type="button"
            onClick={() => void signOut()}
            className="sui-focus flex min-h-11 w-full items-center gap-2 rounded-lg px-3 text-sm text-sui-text hover:bg-sui-moss-800"
          >
            <LogOut className="size-4" strokeWidth={1.75} aria-hidden />
            Cerrar sesión
          </button>
        </div>
      )}
    </div>
  );
}
