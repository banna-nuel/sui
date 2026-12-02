/** "abcd2345" o "ABCD-2345" pasan a "ABCD-2345". */
export function formatPairingCode(code: string): string {
  const clean = code.replace(/[^A-Za-z0-9]/g, '').toUpperCase();
  return clean.length === 8 ? `${clean.slice(0, 4)}-${clean.slice(4)}` : clean;
}

/** Milisegundos restantes a "mm:ss". Nunca negativo. */
export function formatCountdown(remainingMs: number): string {
  const totalSeconds = Math.max(0, Math.ceil(remainingMs / 1000));
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}

const dayMonth = new Intl.DateTimeFormat('es', { day: 'numeric', month: 'short' });

/** Fecha relativa breve: "hace un momento", "hace 5 min", "hace 3 h", "ayer", "12 nov". */
export function formatRelativeTime(isoDate: string, now: number = Date.now()): string {
  const elapsedSeconds = Math.max(0, Math.round((now - Date.parse(isoDate)) / 1000));

  if (elapsedSeconds < 45) {
    return 'hace un momento';
  }

  const minutes = Math.round(elapsedSeconds / 60);
  if (minutes < 60) {
    return `hace ${minutes} min`;
  }

  const hours = Math.round(minutes / 60);
  if (hours < 24) {
    return `hace ${hours} h`;
  }

  if (hours < 48) {
    return 'ayer';
  }

  return dayMonth.format(new Date(isoDate)).replace('.', '');
}

/** A dónde ir tras iniciar sesión si no hay una ruta pendiente. */
export const DEFAULT_SIGNED_IN_PATH = '/panel';

/** Solo rutas internas: evita que "?volver=" lleve a otro sitio. */
export function safeReturnPath(value: string | null): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) {
    return DEFAULT_SIGNED_IN_PATH;
  }

  return value;
}
