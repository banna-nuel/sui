/** Agrupación y filtros de la actividad (en el cliente, según el tipo de evento de la API). */

export type ActivityCategory = 'session' | 'pc' | 'pairing' | 'other';
export type ActivityFilter = 'all' | Exclude<ActivityCategory, 'other'>;

export const ACTIVITY_FILTERS: { id: ActivityFilter; label: string }[] = [
  { id: 'all', label: 'Todo' },
  { id: 'session', label: 'Sesión' },
  { id: 'pc', label: 'PC' },
  { id: 'pairing', label: 'Emparejamiento' },
];

export const CATEGORY_LABELS: Record<ActivityCategory, string> = {
  session: 'Sesión',
  pc: 'PC',
  pairing: 'Emparejamiento',
  other: 'Otro',
};

/** Los tipos son los de src/Sui.Api/Common/AuditTrail.cs ("auth.login", "device.paused"...). */
export function categoryOf(type: string): ActivityCategory {
  if (type.startsWith('auth.') || type.startsWith('user.')) {
    return 'session';
  }

  if (type.startsWith('device.')) {
    return 'pc';
  }

  if (type.startsWith('pairing.') || type.startsWith('link.')) {
    return 'pairing';
  }

  return 'other';
}

export function filterActivity<T extends { type: string }>(items: T[], filter: ActivityFilter): T[] {
  return filter === 'all' ? items : items.filter((item) => categoryOf(item.type) === filter);
}

export interface ActivityDay<T> {
  key: string;
  label: string;
  items: T[];
}

const longDate = new Intl.DateTimeFormat('es', { weekday: 'long', day: 'numeric', month: 'long' });
const longDateWithYear = new Intl.DateTimeFormat('es', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
const clock = new Intl.DateTimeFormat('es', { hour: '2-digit', minute: '2-digit', hour12: false });

/**
 * Agrupa por día local, conservando el orden recibido (del más nuevo al más viejo):
 * "Hoy", "Ayer" y luego la fecha ("Lunes, 30 de noviembre"; con año si no es el actual).
 */
export function groupByDay<T extends { occurredAt: string }>(items: T[], now: Date = new Date()): ActivityDay<T>[] {
  const days: ActivityDay<T>[] = [];
  for (const item of items) {
    const date = new Date(item.occurredAt);
    const key = dayKey(date);
    const last = days[days.length - 1];
    if (last && last.key === key) {
      last.items.push(item);
    } else {
      days.push({ key, label: dayLabel(date, now), items: [item] });
    }
  }

  return days;
}

export function dayLabel(date: Date, now: Date = new Date()): string {
  const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1);
  if (dayKey(date) === dayKey(now)) {
    return 'Hoy';
  }

  if (dayKey(date) === dayKey(yesterday)) {
    return 'Ayer';
  }

  const text = (date.getFullYear() === now.getFullYear() ? longDate : longDateWithYear).format(date);
  return text.charAt(0).toUpperCase() + text.slice(1);
}

/** Hora local "HH:mm". */
export function formatClock(isoDate: string): string {
  return clock.format(new Date(isoDate));
}

function dayKey(date: Date): string {
  return `${date.getFullYear()}-${date.getMonth() + 1}-${date.getDate()}`;
}
