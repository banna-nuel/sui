import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { TriangleAlert } from 'lucide-react';
import hero from '../assets/tulipan-hero.webp';
import { AmbientBackground } from '../components/AmbientBackground';
import { Logo } from '../components/Logo';

interface AuthLayoutProps {
  title: string;
  subtitle: string;
  children: ReactNode;
  footer: ReactNode;
}

/** Login y registro: héroe del tulipán a un lado y formulario al otro; una columna en móvil. */
export function AuthLayout({ title, subtitle, children, footer }: AuthLayoutProps) {
  return (
    <div className="min-h-dvh lg:grid lg:grid-cols-2">
      <AmbientBackground />
      <div className="relative h-56 overflow-hidden sm:h-72 lg:h-auto">
        {/* En móvil se encuadra la parte de arriba para que se vea el capullo completo. */}
        <img src={hero} alt="" className="absolute inset-0 h-full w-full object-cover object-[50%_8%] lg:object-[68%_38%]" />
        <div className="absolute inset-0 bg-gradient-to-t from-black via-black/35 to-transparent lg:bg-gradient-to-r lg:from-black/10 lg:via-black/35 lg:to-black" />
        <p className="absolute bottom-12 left-12 hidden max-w-xs font-serif text-4xl leading-tight text-sui-text lg:block">
          Tu PC, a un mensaje de distancia.
        </p>
      </div>
      <main className="relative flex justify-center px-4 pb-12 sm:px-6 lg:items-center lg:py-12">
        <div className="sui-enter w-full max-w-sm">
          <Logo />
          <h1 className="mt-8 font-serif text-4xl text-sui-text">{title}</h1>
          <p className="mt-2 text-sm text-sui-text-muted">{subtitle}</p>
          <div className="mt-8">{children}</div>
          <div className="mt-6 text-sm text-sui-text-muted">{footer}</div>
        </div>
      </main>
    </div>
  );
}

/** Páginas sencillas y centradas (/vincular, /emparejar, 404) sobre fondo negro limpio. */
export function CenteredPage({ children }: { children: ReactNode }) {
  return (
    <div className="flex min-h-dvh flex-col">
      <AmbientBackground />
      <header className="border-b border-sui-moss-800">
        <div className="mx-auto flex h-16 max-w-5xl items-center px-4 sm:px-6">
          <Link to="/" className="sui-focus inline-flex rounded-lg" aria-label="Ir al inicio">
            <Logo />
          </Link>
        </div>
      </header>
      <main className="flex flex-1 items-center justify-center px-4 pb-16 sm:px-6">
        <div className="sui-enter w-full max-w-md rounded-[18px] border border-sui-moss-700 bg-sui-moss-950 p-6 sm:p-8">
          {children}
        </div>
      </main>
    </div>
  );
}

export function FormError({ message }: { message?: string }) {
  if (!message) {
    return null;
  }

  return (
    <p role="alert" className="flex items-start gap-2 rounded-xl border border-sui-error/50 bg-sui-error/10 px-3 py-2.5 text-sm text-sui-text">
      <TriangleAlert className="mt-0.5 size-4 shrink-0 text-sui-error" strokeWidth={1.75} aria-hidden />
      {message}
    </p>
  );
}

export type CredentialErrors = Partial<Record<'email' | 'password', string>>;

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Las mismas reglas que valida la API (Sui.Shared/Auth/AuthContracts.cs). */
export function validateCredentials(email: string, password: string, isRegistration: boolean): CredentialErrors {
  const errors: CredentialErrors = {};
  const trimmedEmail = email.trim();

  if (!trimmedEmail) {
    errors.email = 'El email es obligatorio.';
  } else if (!EMAIL_PATTERN.test(trimmedEmail) || trimmedEmail.length > 254) {
    errors.email = 'El email no es válido.';
  }

  if (!password) {
    errors.password = 'La contraseña es obligatoria.';
  } else if (password.length > 128) {
    errors.password = 'La contraseña no puede superar los 128 caracteres.';
  } else if (isRegistration && password.length < 10) {
    errors.password = 'La contraseña debe tener al menos 10 caracteres.';
  }

  return errors;
}
