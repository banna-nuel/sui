import { Outlet } from 'react-router';
import { PageShell } from '../components/PageShell';
import { PresenceProvider } from '../realtime/PresenceProvider';

/**
 * Marco del panel: la conexión en vivo al hub (SignalR) vive aquí, así que solo se descarga
 * y se abre al entrar al panel, y se mantiene al pasar de Resumen a Actividad.
 */
export function PanelLayout() {
  return (
    <PresenceProvider>
      <PageShell nav="panel" footer="compact">
        <Outlet />
      </PageShell>
    </PresenceProvider>
  );
}
