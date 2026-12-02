import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Pause, QrCode, RefreshCw, Smartphone, Unplug, WifiOff } from 'lucide-react';
import { api } from '../api/client';
import { errorMessage, unwrap } from '../api/errors';
import { Button } from '../components/Button';
import { CodeDisplay } from '../components/CodeDisplay';
import { Countdown } from '../components/Countdown';
import { QrTile } from '../components/QrTile';
import { useToast } from '../components/Toast';
import { formatRelativeTime } from '../lib/format';
import type { PcBlocker } from '../lib/guide';
import { clearCode, loadCode, saveCode } from '../lib/pairingCodeStore';
import type { StoredPairingCode } from '../lib/pairingCodeStore';
import { patchDevice, queryKeys } from '../lib/queries';
import type { DeviceOverview } from '../lib/queries';

export const OFFLINE_MESSAGE = 'Tu PC está sin conexión. Abre el agente de Sui para continuar.';
export const PAUSED_MESSAGE = 'El agente está en pausa. Reanúdalo para obtener un código.';

/**
 * Paso 2 del panel: obtener código (bloqueado sin conexión o en pausa), código activo con QR
 * y cuenta regresiva, código vencido y celular conectado. Todo en vivo, sin recargar.
 */
export function PairingStep({ overview, blocker }: { overview: DeviceOverview; blocker: PcBlocker }) {
  const queryClient = useQueryClient();
  const toast = useToast();
  const [created, setCreated] = useState<StoredPairingCode | null>(null);
  const [expired, setExpired] = useState(false);

  const { device } = overview;
  const link = overview.activeLink ?? null;
  const pending = overview.pendingPairing ?? null;

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: queryKeys.devices });
    void queryClient.invalidateQueries({ queryKey: queryKeys.activity });
  };

  const createCode = useMutation({
    mutationFn: (deviceId: string) => unwrap(api.POST('/api/pairing/sessions', { body: { deviceId } })),
    onSuccess: (session, deviceId) => {
      const code: StoredPairingCode = { deviceId, ...session };
      saveCode(code);
      setCreated(code);
      setExpired(false);
      // Se marca como pendiente en el caché ya mismo; la API lo confirma al volver a pedir el estado.
      patchDevice(queryClient, deviceId, (current) => ({
        ...current,
        pendingPairing: { sessionId: session.sessionId, expiresAt: session.expiresAt },
      }));
      refresh();
    },
    onError: (error) => {
      toast(errorMessage(error), 'error');
      refresh();
    },
  });

  const disconnect = useMutation({
    mutationFn: (linkId: string) => unwrap(api.POST('/api/pairing/links/{linkId}/revoke', { params: { path: { linkId } } })),
    onSuccess: (_, linkId) => {
      patchDevice(queryClient, device.id, (current) => (current.activeLink?.id === linkId ? { ...current, activeLink: null } : current));
      refresh();
      toast('Celular desconectado');
    },
    onError: (error) => toast(errorMessage(error), 'error'),
  });

  const code = currentCode(created, device.id, pending?.sessionId);
  const announcement = link
    ? link.mobileConnected
      ? 'Celular conectado'
      : 'Celular enlazado'
    : code
      ? 'Código listo'
      : expired
        ? 'El código venció'
        : blocker === 'offline'
          ? 'Tu PC está sin conexión'
          : '';

  return (
    <div className="flex flex-col">
      <p className="sr-only" aria-live="polite">
        {announcement}
      </p>

      {link ? (
        <Connected
          deviceName={device.name}
          mobileConnected={link.mobileConnected}
          since={link.createdAt}
          busy={disconnect.isPending}
          onDisconnect={() => disconnect.mutate(link.id)}
        />
      ) : code && !expired ? (
        <ActiveCode
          code={code}
          busy={createCode.isPending}
          canRegenerate={blocker === null}
          onRegenerate={() => createCode.mutate(device.id)}
          onExpire={() => {
            setExpired(true);
            setCreated(null);
            clearCode(device.id);
            refresh();
          }}
        />
      ) : (
        <GetCode
          deviceName={device.name}
          blocker={blocker}
          expired={expired}
          pendingElsewhere={!code && pending !== null && !expired}
          busy={createCode.isPending}
          onCreate={() => createCode.mutate(device.id)}
        />
      )}
    </div>
  );
}

/**
 * El código que se muestra: solo si es el que la API tiene pendiente para este PC. Así, un código
 * ya canjeado, invalidado por la pausa o reemplazado desde otra pestaña desaparece al instante.
 */
function currentCode(created: StoredPairingCode | null, deviceId: string, pendingSessionId: string | undefined) {
  if (!pendingSessionId) {
    return null;
  }

  if (created && created.deviceId === deviceId && created.sessionId === pendingSessionId && Date.parse(created.expiresAt) > Date.now()) {
    return created;
  }

  return loadCode(deviceId, pendingSessionId);
}

interface GetCodeProps {
  deviceName: string;
  blocker: PcBlocker;
  expired: boolean;
  pendingElsewhere: boolean;
  busy: boolean;
  onCreate: () => void;
}

function GetCode({ deviceName, blocker, expired, pendingElsewhere, busy, onCreate }: GetCodeProps) {
  const title = expired ? 'El código venció' : 'Conecta tu celular';
  const text = expired
    ? 'Los códigos valen 5 minutos. Obtén otro para emparejar tu celular.'
    : pendingElsewhere
      ? 'Hay un código activo abierto en otra pestaña o ventana. Genera otro para verlo aquí.'
      : `Obtén un código y escanéalo con la app de Sui para controlar ${deviceName} desde el chat.`;
  const blockerText = blocker === 'offline' ? OFFLINE_MESSAGE : blocker === 'paused' ? PAUSED_MESSAGE : null;

  return (
    <div className="flex flex-col items-start gap-3">
      <h4 className="text-2xl font-semibold tracking-[-0.02em] text-sui-text">{title}</h4>
      <p className="max-w-md text-sm leading-relaxed text-sui-text-muted">{text}</p>
      {blockerText && (
        <p
          id="pairing-blocker"
          data-testid="pairing-blocker"
          className="flex max-w-md items-start gap-2 rounded-xl border border-sui-cream/25 bg-sui-cream/5 px-3 py-2.5 text-sm text-sui-cream"
        >
          {blocker === 'offline' ? (
            <WifiOff className="mt-0.5 size-4 shrink-0" strokeWidth={1.75} aria-hidden />
          ) : (
            <Pause className="mt-0.5 size-4 shrink-0" strokeWidth={1.75} aria-hidden />
          )}
          {blockerText}
        </p>
      )}
      <Button
        icon={<QrCode className="size-4" strokeWidth={1.75} aria-hidden />}
        disabled={blocker !== null}
        aria-describedby={blockerText ? 'pairing-blocker' : undefined}
        loading={busy}
        onClick={onCreate}
        className="mt-2"
      >
        {expired || pendingElsewhere ? 'Obtener otro código' : 'Obtener código'}
      </Button>
    </div>
  );
}

interface ActiveCodeProps {
  code: StoredPairingCode;
  busy: boolean;
  canRegenerate: boolean;
  onRegenerate: () => void;
  onExpire: () => void;
}

function ActiveCode({ code, busy, canRegenerate, onRegenerate, onExpire }: ActiveCodeProps) {
  return (
    <div className="flex flex-col-reverse items-center gap-8 md:flex-row md:items-center md:justify-between">
      <div className="flex min-w-0 flex-1 flex-col items-center gap-4 text-center md:items-start md:text-left">
        <p className="text-sm text-sui-text-muted">Tu código</p>
        <CodeDisplay code={code.code} />
        <Countdown key={code.sessionId} expiresAt={code.expiresAt} onExpire={onExpire} />
        <p className="max-w-xs text-sm leading-relaxed text-sui-text-muted">
          Abre la app de Sui en tu celular y escanea el QR, o escribe el código.
        </p>
        <Button
          variant="ghost"
          icon={<RefreshCw className="size-4" strokeWidth={1.75} aria-hidden />}
          loading={busy}
          disabled={!canRegenerate}
          onClick={onRegenerate}
          className="-ml-1"
        >
          Generar otro
        </Button>
      </div>
      <QrTile value={code.qrPayload} />
    </div>
  );
}

interface ConnectedProps {
  deviceName: string;
  mobileConnected: boolean;
  since: string;
  busy: boolean;
  onDisconnect: () => void;
}

function Connected({ deviceName, mobileConnected, since, busy, onDisconnect }: ConnectedProps) {
  return (
    <div className="flex flex-col items-start gap-3">
      <div className="flex items-center gap-3">
        <span
          className={`grid size-11 place-items-center rounded-full border bg-sui-moss-900 ${mobileConnected ? 'sui-halo border-sui-glow/40' : 'border-sui-moss-700'}`}
        >
          <Smartphone className={`size-5 ${mobileConnected ? 'text-sui-glow' : 'text-sui-lime-400'}`} strokeWidth={1.5} aria-hidden />
        </span>
        <h4 className="text-2xl font-semibold tracking-[-0.02em] text-sui-text">{mobileConnected ? 'Celular conectado' : 'Celular enlazado'}</h4>
      </div>
      <p className="max-w-md text-sm leading-relaxed text-sui-text-muted">
        {mobileConnected
          ? `Tu celular controla ${deviceName}.`
          : `Tu celular está enlazado con ${deviceName}, pero ahora no tiene la app abierta.`}{' '}
        Enlazado {formatRelativeTime(since)}.
      </p>
      <Button
        variant="danger"
        icon={<Unplug className="size-4" strokeWidth={1.75} aria-hidden />}
        loading={busy}
        onClick={onDisconnect}
        className="mt-2"
      >
        Desconectar
      </Button>
    </div>
  );
}
