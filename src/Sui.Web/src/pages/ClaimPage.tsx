import type { ReactNode } from 'react';
import { Link, useSearchParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, Monitor, TriangleAlert } from 'lucide-react';
import { api } from '../api/client';
import { errorMessage, unwrap } from '../api/errors';
import { Button } from '../components/Button';
import { queryKeys } from '../lib/queries';
import { CenteredPage, FormError } from './AuthLayout';

/** /vincular?d=<token>: el agente del PC abre esta página para vincularse con la cuenta. */
export function ClaimPage() {
  const [params] = useSearchParams();
  const token = params.get('d') ?? '';
  const queryClient = useQueryClient();

  const info = useQuery({
    queryKey: ['claim-info', token],
    queryFn: () => unwrap(api.GET('/api/devices/claim-info', { params: { query: { d: token } } })),
    enabled: token.length > 0,
    retry: false,
  });

  const claim = useMutation({
    mutationFn: () => unwrap(api.POST('/api/devices/claim', { body: { claimToken: token } })),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.devices });
      void queryClient.invalidateQueries({ queryKey: queryKeys.activity });
    },
  });

  if (claim.isSuccess) {
    return (
      <CenteredPage>
        <Status icon={<Check className="size-6 text-sui-glow" strokeWidth={1.75} aria-hidden />} title="PC vinculado">
          <p role="status">
            <span className="text-sui-text">{claim.data.name}</span> ya está vinculado a tu cuenta. Ya puedes cerrar esta pestaña.
          </p>
          <Link to="/" className="sui-focus mt-6 inline-flex rounded text-sm text-sui-lime-300 underline-offset-4 hover:underline">
            Ir al panel
          </Link>
        </Status>
      </CenteredPage>
    );
  }

  if (!token || info.isError) {
    const message = token ? errorMessage(info.error) : 'Este enlace para vincular no es válido.';
    return (
      <CenteredPage>
        <Status icon={<TriangleAlert className="size-6 text-sui-error" strokeWidth={1.75} aria-hidden />} title="No se puede vincular">
          <p role="alert">{message}</p>
          <Link to="/" className="sui-focus mt-6 inline-flex rounded text-sm text-sui-lime-300 underline-offset-4 hover:underline">
            Ir al panel
          </Link>
        </Status>
      </CenteredPage>
    );
  }

  return (
    <CenteredPage>
      <Status icon={<Monitor className="size-6 text-sui-lime-300" strokeWidth={1.75} aria-hidden />} title="Vincular este PC">
        {info.isPending ? (
          <p role="status">Buscando el PC</p>
        ) : (
          <>
            <p>Al vincularlo, podrás controlarlo desde el chat de tu celular.</p>
            <p className="mt-4 inline-flex max-w-full items-center gap-2 rounded-xl border border-sui-moss-700 bg-sui-moss-900 px-3 py-2 text-sui-text">
              <Monitor className="size-4 shrink-0 text-sui-lime-300" strokeWidth={1.75} aria-hidden />
              <span className="truncate" data-testid="claim-device-name">
                {info.data.deviceName}
              </span>
            </p>
            <div className="mt-6 flex flex-col gap-3">
              <FormError message={claim.isError ? errorMessage(claim.error) : undefined} />
              <Button className="w-full" loading={claim.isPending} onClick={() => claim.mutate()}>
                Vincular este PC
              </Button>
            </div>
          </>
        )}
      </Status>
    </CenteredPage>
  );
}

function Status({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return (
    <div className="text-sm text-sui-text-muted">
      <div className="mb-5 grid size-12 place-items-center rounded-full border border-sui-moss-700 bg-sui-moss-900">{icon}</div>
      <h1 className="mb-3 font-serif text-3xl text-sui-text">{title}</h1>
      {children}
    </div>
  );
}
