import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { LoaderCircle } from 'lucide-react';

type Variant = 'primary' | 'secondary' | 'ghost' | 'danger';

const VARIANT_CLASSES: Record<Variant, string> = {
  primary: 'bg-sui-lime-300 text-sui-black sui-halo hover:bg-sui-glow',
  secondary: 'border border-sui-moss-600 bg-sui-moss-900 text-sui-text hover:bg-sui-moss-800',
  ghost: 'text-sui-text-muted hover:bg-sui-moss-900 hover:text-sui-text',
  danger: 'border border-sui-error/70 text-sui-error hover:bg-sui-error/10',
};

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  loading?: boolean;
  icon?: ReactNode;
}

/** Botón con foco visible, destello de rocío al pasar el cursor y estado de carga. */
export function Button({ variant = 'primary', loading = false, icon, children, className = '', disabled, ...rest }: ButtonProps) {
  return (
    <button
      type="button"
      {...rest}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      className={`sui-dew sui-focus inline-flex min-h-11 items-center justify-center gap-2 rounded-xl px-4 text-sm font-medium transition-colors duration-200 disabled:cursor-not-allowed disabled:opacity-50 ${VARIANT_CLASSES[variant]} ${className}`}
    >
      {loading ? <LoaderCircle aria-hidden className="sui-spin size-4" strokeWidth={1.75} /> : icon}
      {children}
    </button>
  );
}
