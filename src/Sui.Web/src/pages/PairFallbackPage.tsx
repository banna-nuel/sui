import { useSearchParams } from 'react-router';
import { Smartphone } from 'lucide-react';
import { CodeDisplay } from '../components/CodeDisplay';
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
      <div className="text-sm text-sui-text-muted">
        <div className="mb-5 grid size-12 place-items-center rounded-full border border-sui-moss-700 bg-sui-moss-900">
          <Smartphone className="size-6 text-sui-lime-300" strokeWidth={1.75} aria-hidden />
        </div>
        <h1 className="mb-3 font-serif text-3xl text-sui-text">Abre la app de Sui en tu celular</h1>
        {isValid ? (
          <>
            <p>Escanea el QR desde la app o escribe este código:</p>
            <div className="my-6">
              <CodeDisplay code={code} />
            </div>
            <p>Este enlace no empareja nada por sí solo: el código se canjea desde la app.</p>
          </>
        ) : (
          <p>Este enlace no trae un código válido. Pide uno nuevo en el panel de Sui.</p>
        )}
      </div>
    </CenteredPage>
  );
}
