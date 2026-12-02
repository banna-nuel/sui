import { describe, expect, it } from 'vitest';
import { formatCountdown, formatPairingCode, formatRelativeTime, safeReturnPath } from './format';

describe('formatPairingCode', () => {
  it('agrupa el código como XXXX-XXXX', () => {
    expect(formatPairingCode('ABCD2345')).toBe('ABCD-2345');
    expect(formatPairingCode('abcd-2345')).toBe('ABCD-2345');
    expect(formatPairingCode(' abcd 2345 ')).toBe('ABCD-2345');
  });

  it('deja tal cual lo que no tiene 8 caracteres', () => {
    expect(formatPairingCode('ABC')).toBe('ABC');
  });
});

describe('formatCountdown', () => {
  it('muestra mm:ss y redondea hacia arriba', () => {
    expect(formatCountdown(5 * 60_000)).toBe('05:00');
    expect(formatCountdown(272_000)).toBe('04:32');
    expect(formatCountdown(59_001)).toBe('01:00');
    expect(formatCountdown(1)).toBe('00:01');
  });

  it('nunca es negativo', () => {
    expect(formatCountdown(0)).toBe('00:00');
    expect(formatCountdown(-5_000)).toBe('00:00');
  });
});

describe('formatRelativeTime', () => {
  const now = Date.parse('2026-11-30T12:00:00Z');
  const ago = (ms: number) => new Date(now - ms).toISOString();

  it('usa frases cortas en español', () => {
    expect(formatRelativeTime(ago(10_000), now)).toBe('hace un momento');
    expect(formatRelativeTime(ago(5 * 60_000), now)).toBe('hace 5 min');
    expect(formatRelativeTime(ago(3 * 3_600_000), now)).toBe('hace 3 h');
    expect(formatRelativeTime(ago(30 * 3_600_000), now)).toBe('ayer');
    expect(formatRelativeTime(ago(10 * 86_400_000), now)).toMatch(/^\d{1,2} \p{L}+$/u);
  });
});

describe('safeReturnPath', () => {
  it('solo acepta rutas internas', () => {
    expect(safeReturnPath('/vincular?d=abc')).toBe('/vincular?d=abc');
    expect(safeReturnPath(null)).toBe('/panel');
    expect(safeReturnPath('https://otro-sitio.com')).toBe('/panel');
    expect(safeReturnPath('//otro-sitio.com')).toBe('/panel');
    expect(safeReturnPath('/\\otro-sitio.com')).toBe('/panel');
  });
});
