import { RefreshCw } from 'lucide-react';
import { useRealtimeState } from '../realtime/PresenceProvider';

/** Aviso discreto cuando se pierde la conexión en tiempo real. */
export function RealtimeNotice() {
  const state = useRealtimeState();
  if (state !== 'reconnecting' && state !== 'disconnected') {
    return null;
  }

  return (
    <p role="status" className="mt-6 inline-flex items-center gap-2 rounded-full border border-sui-moss-700 bg-sui-moss-950 px-3 py-1.5 text-xs text-sui-text-muted">
      <RefreshCw className="sui-spin size-3.5" strokeWidth={1.75} aria-hidden />
      Reconectando el estado en vivo
    </p>
  );
}
