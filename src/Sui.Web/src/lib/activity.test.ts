import { describe, expect, it } from 'vitest';
import { categoryOf, dayLabel, filterActivity, groupByDay } from './activity';

const at = (year: number, month: number, day: number, hour: number) => new Date(year, month - 1, day, hour, 30).toISOString();

const items = [
  { id: '1', type: 'device.paused', occurredAt: at(2026, 12, 1, 18) },
  { id: '2', type: 'pairing.redeemed', occurredAt: at(2026, 12, 1, 9) },
  { id: '3', type: 'auth.login', occurredAt: at(2026, 11, 30, 22) },
  { id: '4', type: 'link.revoked', occurredAt: at(2026, 11, 28, 8) },
  { id: '5', type: 'user.registered', occurredAt: at(2025, 12, 31, 23) },
];

const now = new Date(2026, 11, 1, 20, 0);

describe('categoryOf', () => {
  it('clasifica por el prefijo del tipo de evento', () => {
    expect(categoryOf('auth.login')).toBe('session');
    expect(categoryOf('auth.refresh_retry_accepted')).toBe('session');
    expect(categoryOf('user.registered')).toBe('session');
    expect(categoryOf('device.removed')).toBe('pc');
    expect(categoryOf('pairing.code_created')).toBe('pairing');
    expect(categoryOf('link.revoked')).toBe('pairing');
    expect(categoryOf('algo.nuevo')).toBe('other');
  });
});

describe('filterActivity', () => {
  it('"Todo" devuelve todo y cada filtro solo su categoría, sin cambiar el orden', () => {
    expect(filterActivity(items, 'all')).toHaveLength(5);
    expect(filterActivity(items, 'pc').map((item) => item.id)).toEqual(['1']);
    expect(filterActivity(items, 'pairing').map((item) => item.id)).toEqual(['2', '4']);
    expect(filterActivity(items, 'session').map((item) => item.id)).toEqual(['3', '5']);
  });
});

describe('groupByDay', () => {
  it('agrupa por día local: Hoy, Ayer y la fecha', () => {
    const days = groupByDay(items, now);

    expect(days.map((day) => day.label)).toEqual([
      'Hoy',
      'Ayer',
      'Sábado, 28 de noviembre',
      'Miércoles, 31 de diciembre de 2025',
    ]);
    expect(days[0].items.map((item) => item.id)).toEqual(['1', '2']);
  });

  it('sin eventos no hay grupos', () => {
    expect(groupByDay([], now)).toEqual([]);
  });

  it('la medianoche separa los días', () => {
    expect(dayLabel(new Date(2026, 11, 1, 0, 0), now)).toBe('Hoy');
    expect(dayLabel(new Date(2026, 10, 30, 23, 59), now)).toBe('Ayer');
  });
});
