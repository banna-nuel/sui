import { LogoMark } from './Logo';

/** Estado de carga sobrio mientras se recupera la sesión o llega una página. */
export function LoadingScreen() {
  return (
    <div role="status" className="grid min-h-dvh place-items-center">
      <div className="flex flex-col items-center gap-4">
        <LogoMark size={44} />
        <p className="text-sm text-sui-text-muted">Cargando</p>
      </div>
    </div>
  );
}
