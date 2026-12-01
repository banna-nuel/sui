import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { ChevronDown, CircleUser, LogOut } from 'lucide-react';
import { useAuth } from '../auth/AuthProvider';
import { Logo } from '../components/Logo';
import { fetchMe, queryKeys } from '../lib/queries';

/** Cabecera mínima: logo a la izquierda, menú de cuenta a la derecha. */
export function Header() {
  return (
    <header className="border-b border-sui-moss-800">
      <div className="mx-auto flex h-16 max-w-5xl items-center justify-between px-4 sm:px-6">
        <Logo />
        <AccountMenu />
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
        className="sui-focus flex min-h-11 items-center gap-2 rounded-xl px-3 text-sm text-sui-text-muted transition-colors hover:bg-sui-moss-900 hover:text-sui-text"
      >
        <CircleUser className="size-5" strokeWidth={1.5} aria-hidden />
        <span className="hidden max-w-[14rem] truncate sm:inline">{email}</span>
        <ChevronDown className="size-4" strokeWidth={1.75} aria-hidden />
      </button>
      {open && (
        <div
          id="account-menu"
          className="sui-enter absolute right-0 top-13 z-20 w-64 rounded-xl border border-sui-moss-700 bg-sui-moss-900 p-2 shadow-2xl shadow-black"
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
