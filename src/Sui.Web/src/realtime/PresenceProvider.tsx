import { createContext, useContext, useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import type { QueryClient } from '@tanstack/react-query';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { getFreshAccessToken } from '../auth/session';
import { patchDevice, queryKeys } from '../lib/queries';
import { PRESENCE_HUB_PATH, PresenceEvents } from './events';
import type { DevicePresenceEvent, DeviceRemovedEvent, DeviceStatusEvent, LinkStatusEvent } from './events';
import type { DeviceOverview } from '../lib/queries';

export type RealtimeState = 'connecting' | 'connected' | 'reconnecting' | 'disconnected';

const RealtimeContext = createContext<RealtimeState>('connecting');

/**
 * Conexión al hub /hubs/presence mientras el dashboard está abierto. Cada evento se refleja en
 * el caché de TanStack Query; al reconectar se vuelve a pedir el estado a la API, que es la
 * fuente de verdad (refrescar la página reconstruye lo mismo).
 */
export function PresenceProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [state, setState] = useState<RealtimeState>('connecting');

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl(PRESENCE_HUB_PATH, { accessTokenFactory: async () => (await getFreshAccessToken()) ?? '' })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: ({ previousRetryCount }) => Math.min(30_000, 1_000 * 2 ** previousRetryCount),
      })
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on(PresenceEvents.DevicePresenceChanged, (change: DevicePresenceEvent) => {
      patchDevice(queryClient, change.deviceId, (overview) => ({
        ...overview,
        device: { ...overview.device, isOnline: change.isOnline, lastSeenAt: change.lastSeenAt },
      }));
    });

    connection.on(PresenceEvents.LinkStatusChanged, (change: LinkStatusEvent) => {
      patchDevice(queryClient, change.deviceId, (overview) => {
        if (change.status === 'Revoked' && overview.activeLink?.id === change.linkId) {
          return { ...overview, activeLink: null };
        }

        if (change.status === 'Active' && overview.activeLink?.id === change.linkId) {
          return { ...overview, activeLink: { ...overview.activeLink, mobileConnected: change.mobileConnected } };
        }

        return overview;
      });
      refreshFromApi(queryClient);
    });

    connection.on(PresenceEvents.DeviceStatusChanged, (change: DeviceStatusEvent) => {
      patchDevice(queryClient, change.deviceId, (overview) => ({
        ...overview,
        device: { ...overview.device, status: change.status },
      }));
      refreshFromApi(queryClient);
    });

    connection.on(PresenceEvents.DeviceRemoved, (change: DeviceRemovedEvent) => {
      queryClient.setQueryData<DeviceOverview[]>(queryKeys.devices, (devices) =>
        devices?.filter((overview) => overview.device.id !== change.deviceId),
      );
      refreshFromApi(queryClient);
    });

    connection.onreconnecting(() => setState('reconnecting'));
    connection.onreconnected(() => {
      setState('connected');
      refreshFromApi(queryClient);
    });
    connection.onclose(() => setState('disconnected'));

    let stopped = false;
    let retryTimer: ReturnType<typeof setTimeout> | undefined;

    const start = async () => {
      try {
        setState('connecting');
        await connection.start();
        if (!stopped) {
          setState('connected');
          refreshFromApi(queryClient);
        }
      } catch {
        if (!stopped) {
          setState('disconnected');
          retryTimer = setTimeout(() => void start(), 5_000);
        }
      }
    };

    void start();

    return () => {
      stopped = true;
      clearTimeout(retryTimer);
      void connection.stop();
    };
  }, [queryClient]);

  return <RealtimeContext.Provider value={state}>{children}</RealtimeContext.Provider>;
}

export function useRealtimeState(): RealtimeState {
  return useContext(RealtimeContext);
}

function refreshFromApi(queryClient: QueryClient) {
  void queryClient.invalidateQueries({ queryKey: queryKeys.devices });
  void queryClient.invalidateQueries({ queryKey: queryKeys.activity });
}
