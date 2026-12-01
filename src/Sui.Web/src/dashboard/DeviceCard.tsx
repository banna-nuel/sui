import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Monitor, Pause, Play, Unlink, Unplug } from 'lucide-react';
import { api } from '../api/client';
import { errorMessage, unwrap } from '../api/errors';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { StatusIndicator } from '../components/StatusIndicator';
import type { StatusTone } from '../components/StatusIndicator';
import { useToast } from '../components/Toast';
import { formatRelativeTime } from '../lib/format';
import { patchDevice, queryKeys } from '../lib/queries';
import type { DeviceOverview } from '../lib/queries';

const icon = <Monitor className="size-4" strokeWidth={1.75} aria-hidden />;

/** Tarjeta "Tu PC": estado en vivo, pausa o reanudación y "Desconectar todo". */
export function DeviceCard({ overview }: { overview: DeviceOverview | undefined }) {
  const queryClient = useQueryClient();
  const toast = useToast();
  const [confirming, setConfirming] = useState(false);
  const [removing, setRemoving] = useState(false);

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: queryKeys.devices });
    void queryClient.invalidateQueries({ queryKey: queryKeys.activity });
  };

  const setPaused = useMutation({
    mutationFn: ({ deviceId, pause }: { deviceId: string; pause: boolean }) =>
      unwrap(
        pause
          ? api.POST('/api/devices/{deviceId}/pause', { params: { path: { deviceId } } })
          : api.POST('/api/devices/{deviceId}/resume', { params: { path: { deviceId } } }),
      ),
    onSuccess: (device) => {
      patchDevice(queryClient, device.id, (current) => ({ ...current, device }));
      refresh();
      toast(device.status === 'Paused' ? 'Agente en pausa' : 'Agente reanudado');
    },
    onError: (error) => toast(errorMessage(error), 'error'),
  });

  const disconnectAll = useMutation({
    mutationFn: () => unwrap(api.POST('/api/pairing/disconnect-all')),
    onSuccess: (result) => {
      setConfirming(false);
      refresh();
      toast(result.revokedLinks === 0 ? 'No había celulares conectados.' : 'Se desconectaron todos los celulares.');
    },
    onError: (error) => {
      setConfirming(false);
      toast(errorMessage(error), 'error');
    },
  });

  const remove = useMutation({
    mutationFn: (deviceId: string) =>
      unwrap(api.DELETE('/api/devices/{deviceId}', { params: { path: { deviceId } } })),
    onSuccess: () => {
      setRemoving(false);
      refresh();
      toast('PC desvinculado');
    },
    onError: (error) => {
      setRemoving(false);
      toast(errorMessage(error), 'error');
    },
  });

  if (!overview) {
    return (
      <Card title="Tu PC" icon={icon}>
        <p className="text-sm text-sui-text-muted">Cuando vincules tu PC, aquí verás si está en línea.</p>
      </Card>
    );
  }

  const { device } = overview;
  const paused = device.status === 'Paused';
  const tone: StatusTone = paused ? 'paused' : device.isOnline ? 'online' : 'offline';
  const label = paused ? 'En pausa' : device.isOnline ? 'En línea' : 'Sin conexión';
  const seen = device.isOnline
    ? 'Conectado ahora'
    : device.lastSeenAt
      ? `Visto ${formatRelativeTime(device.lastSeenAt)}`
      : 'Todavía no se ha conectado';

  return (
    <Card title="Tu PC" icon={icon}>
      <p className="truncate font-serif text-2xl text-sui-text" data-testid="device-name">
        {device.name}
      </p>
      <div className="mt-2 flex flex-wrap items-center gap-x-4 gap-y-1" data-testid="device-status">
        <StatusIndicator tone={tone} label={label} />
        <span className="text-sm text-sui-text-muted">{seen}</span>
      </div>
      {paused && (
        <p className="mt-3 text-sm leading-relaxed text-sui-cream">
          En pausa no se pueden emparejar celulares y el PC no acepta órdenes.
        </p>
      )}
      <div className="mt-5 flex flex-wrap gap-2">
        <Button
          variant="secondary"
          icon={paused ? <Play className="size-4" strokeWidth={1.75} aria-hidden /> : <Pause className="size-4" strokeWidth={1.75} aria-hidden />}
          loading={setPaused.isPending}
          onClick={() => setPaused.mutate({ deviceId: device.id, pause: !paused })}
          className="flex-1 whitespace-nowrap"
        >
          {paused ? 'Reanudar' : 'Pausar agente'}
        </Button>
        <Button
          variant="danger"
          icon={<Unplug className="size-4" strokeWidth={1.75} aria-hidden />}
          onClick={() => setConfirming(true)}
          className="flex-1 whitespace-nowrap"
        >
          Desconectar todo
        </Button>
      </div>
      <ConfirmDialog
        open={confirming}
        title="¿Desconectar todo?"
        description="Se cortará el enlace de todos los celulares con tus PCs. Para volver a usarlos tendrás que emparejarlos otra vez."
        confirmLabel="Desconectar todo"
        busy={disconnectAll.isPending}
        onConfirm={() => disconnectAll.mutate()}
        onCancel={() => setConfirming(false)}
      />
      <div className="mt-4 border-t border-sui-moss-800 pt-3">
        <Button
          variant="ghost"
          icon={<Unlink className="size-4" strokeWidth={1.75} aria-hidden />}
          onClick={() => setRemoving(true)}
          className="w-full text-sui-error! hover:text-sui-error! sm:w-auto"
        >
          Desvincular este PC
        </Button>
      </div>
      <ConfirmDialog
        open={removing}
        title="¿Desvincular este PC?"
        description="Se quitará de tu cuenta y se desconectarán sus celulares. Tendrás que volver a vincularlo desde el agente."
        confirmLabel="Desvincular"
        busy={remove.isPending}
        onConfirm={() => remove.mutate(device.id)}
        onCancel={() => setRemoving(false)}
      />
    </Card>
  );
}
