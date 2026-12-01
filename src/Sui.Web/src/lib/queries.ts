import type { QueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import { unwrap } from '../api/errors';
import type { components } from '../api/schema';

export type DeviceOverview = components['schemas']['DeviceOverviewDto'];
export type ActivityPage = components['schemas']['ActivityPageResponse'];
export type PairingSession = components['schemas']['PairingSessionResponse'];

export const queryKeys = {
  devices: ['devices'] as const,
  activity: ['activity'] as const,
  me: ['me'] as const,
};

export const ACTIVITY_PAGE_SIZE = 8;

export const fetchDevices = () => unwrap(api.GET('/api/devices'));

export const fetchMe = () => unwrap(api.GET('/api/auth/me'));

export const fetchActivity = (before: string | undefined) =>
  unwrap(api.GET('/api/activity', { params: { query: { take: ACTIVITY_PAGE_SIZE, before } } }));

/**
 * La v1 muestra un solo PC: el que está en línea; si ninguno, el visto más recientemente;
 * si ninguno se vio, el vinculado más recientemente.
 */
export function pickPrimaryDevice(devices: DeviceOverview[] | undefined): DeviceOverview | undefined {
  if (!devices || devices.length === 0) {
    return undefined;
  }

  const online = devices.find((overview) => overview.device.isOnline);
  if (online) {
    return online;
  }

  return [...devices].sort((a, b) => lastActivity(b) - lastActivity(a))[0];
}

/** Aplica un cambio local a un PC del caché (por ejemplo, al llegar un evento del hub). */
export function patchDevice(
  queryClient: QueryClient,
  deviceId: string,
  update: (overview: DeviceOverview) => DeviceOverview,
): void {
  queryClient.setQueryData<DeviceOverview[]>(queryKeys.devices, (devices) =>
    devices?.map((overview) => (overview.device.id === deviceId ? update(overview) : overview)),
  );
}

function lastActivity(overview: DeviceOverview): number {
  return Date.parse(overview.device.lastSeenAt ?? overview.device.createdAt);
}
