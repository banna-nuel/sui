import { useSearchParams } from 'react-router';
import { Smartphone, TriangleAlert } from 'lucide-react';
import { ButtonLink } from '../components/Button';
import { CodeDisplay } from '../components/CodeDisplay';
import { EmptyState } from '../components/EmptyState';
import { formatPairingCode } from '../lib/format';
import { CenteredPage } from './AuthLayout';

/**
 * /emparejar?c=<código>: respaldo del enlace del QR cuando se abre en un navegador.
 * No canjea nada: solo la app del celular canjea códigos.
 */
export function PairFallbackPage() {
  const [params] = useSearchParams();
  const code = formatPairingCode(params.get('c') ?? '');
  const isValid = /^[A-Z0-9]{4}-[A-Z0-9]{4}$/.test(code);

  return (
    <CenteredPage>
      {isValid ? (
        <EmptyState as="h1" icon={<Smartphone className="size-6 text-sui-lime-300" strokeWidth={1.75} aria-hidden />} title="Abre la app de Sui en tu celular">
          <p>Escanea el QR desde la app o escribe este código:</p>
          <div className="my-2">
            <CodeDisplay code={code} />
          </div>
          <p>Este enlace no empareja nada por sí solo: el código se canjea desde la app.</p>
        </EmptyState>
      ) : (
        <EmptyState
          as="h1"
          icon={<TriangleAlert className="size-6 text-sui-error" strokeWidth={1.75} aria-hidden />}
          title="Este enlace no trae un código"
          actions={<ButtonLink to="/panel">Pedir un código en el panel</ButtonLink>}
        >
          <p>Los códigos se piden desde el panel, con tu PC en línea, y vencen a los 5 minutos.</p>
        </EmptyState>
      )}
    </CenteredPage>
  );
}
