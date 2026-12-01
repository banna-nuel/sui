import { useQuery } from '@tanstack/react-query';
import { RefreshCw } from 'lucide-react';
import { AmbientBackground } from '../components/AmbientBackground';
import { ActivityPanel } from '../dashboard/ActivityPanel';
import { DeviceCard } from '../dashboard/DeviceCard';
import { Header } from '../dashboard/Header';
import { PairingCard } from '../dashboard/PairingCard';
import { fetchDevices, pickPrimaryDevice, queryKeys } from '../lib/queries';
import { PresenceProvider, useRealtimeState } from '../realtime/PresenceProvider';

export function DashboardPage() {
  return (
    <PresenceProvider>
      <Dashboard />
    </PresenceProvider>
  );
}

function Dashboard() {
  const devices = useQuery({ queryKey: queryKeys.devices, queryFn: fetchDevices });
  const primary = pickPrimaryDevice(devices.data);

  return (
    <div className="min-h-dvh">
      <AmbientBackground />
      <Header />
      <main className="mx-auto w-full max-w-5xl px-4 pb-28 pt-6 sm:px-6 sm:pt-8">
        <h1 className="sr-only">Panel de Sui</h1>
        <RealtimeNotice />
        <div className="grid items-start gap-5 lg:grid-cols-[minmax(0,1.55fr)_minmax(0,1fr)]">
          <PairingCard overview={primary} loading={devices.isPending} />
          <div className="flex flex-col gap-5">
            <DeviceCard overview={primary} />
            <ActivityPanel />
          </div>
        </div>
      </main>
    </div>
  );
}

/** Aviso discreto cuando se pierde la conexión en tiempo real. */
function RealtimeNotice() {
  const state = useRealtimeState();
  if (state !== 'reconnecting' && state !== 'disconnected') {
    return null;
  }

  return (
    <p role="status" className="mb-4 inline-flex items-center gap-2 rounded-full border border-sui-moss-700 bg-sui-moss-950 px-3 py-1.5 text-xs text-sui-text-muted">
      <RefreshCw className="sui-spin size-3.5" strokeWidth={1.75} aria-hidden />
      Reconectando el estado en vivo
    </p>
  );
}
