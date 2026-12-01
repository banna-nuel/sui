import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Monitor, QrCode, RefreshCw, Smartphone, Unplug } from 'lucide-react';
import { api } from '../api/client';
import { errorMessage, unwrap } from '../api/errors';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { CodeDisplay } from '../components/CodeDisplay';
import { Countdown } from '../components/Countdown';
import { QrTile } from '../components/QrTile';
import { useToast } from '../components/Toast';
import { formatRelativeTime } from '../lib/format';
import { clearCode, loadCode, saveCode } from '../lib/pairingCodeStore';
import type { StoredPairingCode } from '../lib/pairingCodeStore';
import { patchDevice, queryKeys } from '../lib/queries';
import type { DeviceOverview } from '../lib/queries';

/**
 * Tarjeta principal "Emparejar celular". Estados (todos en vivo, sin recargar):
 * sin PC, PC sin código, código activo (con QR y cuenta regresiva), código vencido
 * y celular conectado.
 */
export function PairingCard({ overview, loading }: { overview: DeviceOverview | undefined; loading: boolean }) {
  return (
    <Card title="Emparejar celular" icon={<Smartphone className="size-4" strokeWidth={1.75} aria-hidden />}>
      {loading ? <p className="text-sm text-sui-text-muted">Cargando</p> : <PairingState overview={overview} />}
    </Card>
  );
}

function PairingState({ overview }: { overview: DeviceOverview | undefined }) {
  const queryClient = useQueryClient();
  const toast = useToast();
  const [created, setCreated] = useState<StoredPairingCode | null>(null);
  const [expired, setExpired] = useState(false);

  const device = overview?.device;
  const link = overview?.activeLink ?? null;
  const pending = overview?.pendingPairing ?? null;

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: queryKeys.devices });
    void queryClient.invalidateQueries({ queryKey: queryKeys.activity });
  };

  const createCode = useMutation({
    mutationFn: (deviceId: string) =>
      unwrap(api.POST('/api/pairing/sessions', { body: { deviceId } })),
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
    onError: (error) => toast(errorMessage(error), 'error'),
  });

  const disconnect = useMutation({
    mutationFn: (linkId: string) =>
      unwrap(api.POST('/api/pairing/links/{linkId}/revoke', { params: { path: { linkId } } })),
    onSuccess: (_, linkId) => {
      if (device) {
        patchDevice(queryClient, device.id, (current) =>
          current.activeLink?.id === linkId ? { ...current, activeLink: null } : current,
        );
      }
      refresh();
      toast('Celular desconectado');
    },
    onError: (error) => toast(errorMessage(error), 'error'),
  });

  if (!device) {
    return <NoDevice />;
  }

  const code = currentCode(created, device.id, pending?.sessionId);
  const paused = device.status === 'Paused';
  const announcement = link ? (link.mobileConnected ? 'Celular conectado' : 'Celular enlazado') : code ? 'Código listo' : expired ? 'El código venció' : '';

  return (
    <div className="flex h-full flex-col">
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
          paused={paused}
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

function NoDevice() {
  return (
    <div className="flex flex-col items-start gap-4 py-4">
      <span className="grid size-12 place-items-center rounded-full border border-sui-moss-700 bg-sui-moss-900">
        <Monitor className="size-6 text-sui-leaf-500" strokeWidth={1.5} aria-hidden />
      </span>
      <h3 className="font-serif text-3xl text-sui-text">Aún no hay un PC vinculado</h3>
      <p className="max-w-md text-sm leading-relaxed text-sui-text-muted">
        Para emparejar tu celular primero hay que vincular un PC. El agente de Sui se instala en el PC y, la primera
        vez que se abre, te trae a esta web para vincularlo con tu cuenta.
      </p>
    </div>
  );
}

interface GetCodeProps {
  deviceName: string;
  paused: boolean;
  expired: boolean;
  pendingElsewhere: boolean;
  busy: boolean;
  onCreate: () => void;
}

function GetCode({ deviceName, paused, expired, pendingElsewhere, busy, onCreate }: GetCodeProps) {
  const title = expired ? 'El código venció' : 'Conecta tu celular';
  const text = expired
    ? 'Los códigos valen 5 minutos. Obtén otro para emparejar tu celular.'
    : pendingElsewhere
      ? 'Hay un código activo abierto en otra pestaña o ventana. Genera otro para verlo aquí.'
      : `Obtén un código y escanéalo con la app de Sui para controlar ${deviceName} desde el chat.`;

  return (
    <div className="flex flex-col items-start gap-4 py-4">
      <span className="grid size-12 place-items-center rounded-full border border-sui-moss-700 bg-sui-moss-900">
        <QrCode className="size-6 text-sui-lime-300" strokeWidth={1.5} aria-hidden />
      </span>
      <h3 className="font-serif text-3xl text-sui-text">{title}</h3>
      <p className="max-w-md text-sm leading-relaxed text-sui-text-muted">{text}</p>
      {paused && <p className="text-sm text-sui-cream">El agente está en pausa. Reanúdalo para obtener un código.</p>}
      <Button
        icon={<QrCode className="size-4" strokeWidth={1.75} aria-hidden />}
        disabled={paused}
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
  onRegenerate: () => void;
  onExpire: () => void;
}

function ActiveCode({ code, busy, onRegenerate, onExpire }: ActiveCodeProps) {
  return (
    <div className="flex flex-col-reverse items-center gap-8 py-2 md:flex-row md:items-center md:justify-between">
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
    <div className="flex flex-col items-start gap-4 py-4">
      <span className={`grid size-14 place-items-center rounded-full border bg-sui-moss-900 ${mobileConnected ? 'sui-halo border-sui-glow/40' : 'border-sui-moss-700'}`}>
        <Smartphone className={`size-7 ${mobileConnected ? 'text-sui-glow' : 'text-sui-lime-400'}`} strokeWidth={1.5} aria-hidden />
      </span>
      <h3 className="font-serif text-3xl text-sui-text">{mobileConnected ? 'Celular conectado' : 'Celular enlazado'}</h3>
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
