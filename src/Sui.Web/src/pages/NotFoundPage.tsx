import { useAuth } from '../auth/AuthProvider';
import { ButtonLink } from '../components/Button';
import { PageShell } from '../components/PageShell';

export function NotFoundPage() {
  const { status } = useAuth();

  return (
    <PageShell footer="compact">
      <div className="sui-container py-20 sm:py-28">
        <p aria-hidden="true" className="text-[clamp(6rem,24vw,15rem)] font-extrabold leading-none tracking-[-0.07em] text-sui-leaf-500">
          404
        </p>
        <h1 className="mt-6 text-3xl font-bold tracking-[-0.03em] text-sui-text sm:text-4xl">No encontramos esta página</h1>
        <p className="mt-3 max-w-md text-sm leading-relaxed text-sui-text-muted">
          Puede que el enlace esté incompleto o que la página ya no exista.
        </p>
        <div className="mt-8 flex flex-wrap gap-3">
          <ButtonLink to="/">Volver al inicio</ButtonLink>
          {status === 'authenticated' && (
            <ButtonLink to="/panel" variant="secondary">
              Ir al panel
            </ButtonLink>
          )}
        </div>
      </div>
    </PageShell>
  );
}
