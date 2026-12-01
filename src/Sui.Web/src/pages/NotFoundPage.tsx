import { Link } from 'react-router';
import { CenteredPage } from './AuthLayout';

export function NotFoundPage() {
  return (
    <CenteredPage>
      <p className="font-mono text-sm text-sui-text-muted">404</p>
      <h1 className="mt-2 font-serif text-3xl text-sui-text">No encontramos esta página</h1>
      <p className="mt-3 text-sm text-sui-text-muted">Puede que el enlace esté incompleto o que la página ya no exista.</p>
      <Link to="/" className="sui-focus mt-6 inline-flex rounded text-sm text-sui-lime-300 underline-offset-4 hover:underline">
        Volver al inicio
      </Link>
    </CenteredPage>
  );
}
