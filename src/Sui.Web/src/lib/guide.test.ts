import { describe, expect, it } from 'vitest';
import { guideFor, guideLead } from './guide';
import type { DeviceOverview } from './queries';

function overview(changes: { status?: string; isOnline?: boolean; linked?: boolean } = {}): DeviceOverview {
  return {
    device: {
      id: 'pc-1',
      name: 'Escritorio',
      status: changes.status ?? 'Active',
      isOnline: changes.isOnline ?? true,
      lastSeenAt: null,
      createdAt: '2026-12-01T10:00:00Z',
    },
    activeLink: changes.linked
      ? { id: 'link-1', createdAt: '2026-12-01T10:05:00Z', mobileConnected: true }
      : null,
    pendingPairing: null,
  } as unknown as DeviceOverview;
}

describe('guideFor', () => {
  it('sin PC: vincular es el paso actual y emparejar queda pendiente', () => {
    expect(guideFor(undefined)).toEqual({ link: 'current', pair: 'pending', chat: 'locked', blocker: null });
  });

  it('con el PC en línea y sin celular: emparejar es el paso actual, sin bloqueo', () => {
    expect(guideFor(overview())).toEqual({ link: 'done', pair: 'current', chat: 'locked', blocker: null });
  });

  it('con un celular enlazado: los dos primeros pasos están hechos', () => {
    expect(guideFor(overview({ linked: true }))).toMatchObject({ link: 'done', pair: 'done', chat: 'locked' });
  });

  it('PC sin conexión: emparejar sigue siendo el paso actual, pero bloqueado', () => {
    expect(guideFor(overview({ isOnline: false }))).toMatchObject({ pair: 'current', blocker: 'offline' });
  });

  it('la pausa manda sobre la conexión', () => {
    expect(guideFor(overview({ status: 'Paused' })).blocker).toBe('paused');
    expect(guideFor(overview({ status: 'Paused', isOnline: false })).blocker).toBe('paused');
  });

  it('el chat siempre está bloqueado', () => {
    expect(guideFor(overview({ linked: true })).chat).toBe('locked');
  });
});

describe('guideLead', () => {
  it('describe el siguiente paso según el estado', () => {
    expect(guideLead(guideFor(undefined))).toBe('Empieza por vincular tu PC.');
    expect(guideLead(guideFor(overview()))).toBe('Ahora, empareja tu celular.');
    expect(guideLead(guideFor(overview({ isOnline: false })))).toMatch(/sin conexión/);
    expect(guideLead(guideFor(overview({ status: 'Paused' })))).toMatch(/en pausa/);
    expect(guideLead(guideFor(overview({ linked: true })))).toMatch(/Todo listo/);
  });
});
