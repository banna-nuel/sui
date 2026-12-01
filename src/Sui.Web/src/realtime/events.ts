/**
 * Eventos del hub de presencia, escritos a mano.
 * Espejo de src/Sui.Shared/Realtime/PresenceContracts.cs: mismos nombres de evento y
 * mismos campos (SignalR los envía en camelCase). Si cambia allí, cambia aquí.
 */
export const PRESENCE_HUB_PATH = '/hubs/presence';

export const PresenceEvents = {
  DevicePresenceChanged: 'DevicePresenceChanged',
  LinkStatusChanged: 'LinkStatusChanged',
  DeviceStatusChanged: 'DeviceStatusChanged',
  DeviceRemoved: 'DeviceRemoved',
} as const;

export type DeviceStatus = 'Unclaimed' | 'Active' | 'Paused' | 'Removed';

export type LinkStatus = 'Active' | 'Revoked';

/** El PC se conectó o se desconectó. */
export interface DevicePresenceEvent {
  deviceId: string;
  isOnline: boolean;
  lastSeenAt: string | null;
}

/** Un enlace se creó, se revocó o cambió la conexión del celular. */
export interface LinkStatusEvent {
  linkId: string;
  deviceId: string;
  status: LinkStatus;
  mobileConnected: boolean;
}

/** El usuario desvinculó el PC de su cuenta. */
export interface DeviceRemovedEvent {
  deviceId: string;
}

/** El PC se pausó o se reanudó. */
export interface DeviceStatusEvent {
  deviceId: string;
  status: DeviceStatus;
}
