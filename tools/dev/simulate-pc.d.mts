// Tipos de tools/dev/simulate-pc.mjs para usarlo desde las pruebas e2e en TypeScript.

export interface PcRegistration {
  deviceId: string;
  deviceSecret: string;
  claimToken: string;
  claimUrl: string;
  claimExpiresAt: string;
}

export interface HubConnectionResult {
  status: 'online' | 'rejected';
  close?: () => Promise<void>;
}

export function registerPc(webUrl: string, name: string): Promise<PcRegistration>;

export function connectToPresenceHub(
  webUrl: string,
  accessToken: string,
  onEvent?: (event: string, data: unknown) => void,
): Promise<HubConnectionResult>;

export function startSimulatedPc(options: {
  webUrl: string;
  name: string;
  onEvent?: (event: string, data: unknown) => void;
  timeoutMs?: number;
}): Promise<{
  registration: PcRegistration;
  claimUrl: string;
  waitUntilOnline: () => Promise<void>;
  stop: () => Promise<void>;
}>;
