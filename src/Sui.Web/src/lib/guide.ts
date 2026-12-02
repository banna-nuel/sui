import type { DeviceOverview } from './queries';

/** Estado de un paso de la guía del panel. */
export type StepState = 'done' | 'current' | 'pending' | 'locked';

/** Por qué no se puede emparejar ahora mismo, aunque el PC esté vinculado. */
export type PcBlocker = 'offline' | 'paused' | null;

export interface Guide {
  link: StepState;
  pair: StepState;
  chat: StepState;
  blocker: PcBlocker;
}

/**
 * La guía de tres pasos sale de lo que ya devuelve GET /api/devices (no hace falta otro endpoint):
 * 1. Vincula tu PC: hecho si hay un PC; si no, es el paso actual.
 * 2. Empareja tu celular: pendiente sin PC; hecho con un celular enlazado; si no, el actual
 *    (aunque el PC esté sin conexión o en pausa: el paso lo explica y bloquea su acción).
 * 3. Chatea con tu PC: siempre bloqueado ("Próximamente").
 */
export function guideFor(overview: DeviceOverview | undefined): Guide {
  if (!overview) {
    return { link: 'current', pair: 'pending', chat: 'locked', blocker: null };
  }

  return {
    link: 'done',
    pair: overview.activeLink ? 'done' : 'current',
    chat: 'locked',
    blocker: pcBlocker(overview),
  };
}

/** La pausa manda sobre la conexión: un PC en pausa lo está aunque esté en línea. */
export function pcBlocker(overview: DeviceOverview): PcBlocker {
  if (overview.device.status === 'Paused') {
    return 'paused';
  }

  return overview.device.isOnline ? null : 'offline';
}

/** Frase bajo el título del panel, según el paso actual. */
export function guideLead(guide: Guide): string {
  if (guide.link === 'current') {
    return 'Empieza por vincular tu PC.';
  }

  if (guide.pair === 'done') {
    return 'Todo listo: tu celular está enlazado con tu PC.';
  }

  if (guide.blocker === 'offline') {
    return 'Tu PC está sin conexión. En cuanto vuelva, podrás emparejar tu celular.';
  }

  if (guide.blocker === 'paused') {
    return 'El agente está en pausa. Reanúdalo para emparejar tu celular.';
  }

  return 'Ahora, empareja tu celular.';
}
