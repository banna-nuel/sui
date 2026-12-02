import { useSearchParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, CircleHelp, Monitor, TriangleAlert } from 'lucide-react';
import { api } from '../api/client';
import { errorMessage, unwrap } from '../api/errors';
import { Button, ButtonLink } from '../components/Button';
import { EmptyState } from '../components/EmptyState';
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
        <EmptyState
          as="h1"
          icon={<Check className="size-6 text-sui-glow" strokeWidth={1.75} aria-hidden />}
          title="PC vinculado"
          actions={<ButtonLink to="/panel">Ir al panel</ButtonLink>}
        >
          <p role="status">
            <span className="text-sui-text">{claim.data.name}</span> ya está vinculado a tu cuenta. Ya puedes cerrar esta
            pestaña.
          </p>
        </EmptyState>
      </CenteredPage>
    );
  }

  if (!token || info.isError) {
    const message = token ? errorMessage(info.error) : 'Este enlace para vincular no es válido.';
    return (
      <CenteredPage>
        <EmptyState
          as="h1"
          icon={<TriangleAlert className="size-6 text-sui-error" strokeWidth={1.75} aria-hidden />}
          title="No se puede vincular"
          actions={
            <>
              <ButtonLink to="/panel">Ir al panel</ButtonLink>
              <ButtonLink
                to="/ayuda#enlace-vincular"
                variant="ghost"
                icon={<CircleHelp className="size-4" strokeWidth={1.75} aria-hidden />}
              >
                Ver ayuda
              </ButtonLink>
            </>
          }
        >
          <p role="alert">{message}</p>
          <p>Abre otra vez el agente de Sui en tu PC: te traerá un enlace nuevo.</p>
        </EmptyState>
      </CenteredPage>
    );
  }

  return (
    <CenteredPage>
      <EmptyState as="h1" icon={<Monitor className="size-6 text-sui-lime-300" strokeWidth={1.75} aria-hidden />} title="Vincular este PC">
        {info.isPending ? (
          <p role="status">Buscando el PC</p>
        ) : (
          <>
            <p>Al vincularlo, verás su estado en tu panel y podrás emparejar tu celular con él.</p>
            <p className="inline-flex max-w-full items-center gap-2 self-start rounded-xl border border-sui-moss-700 bg-sui-moss-900 px-3 py-2 text-sui-text">
              <Monitor className="size-4 shrink-0 text-sui-lime-300" strokeWidth={1.75} aria-hidden />
              <span className="truncate" data-testid="claim-device-name">
                {info.data.deviceName}
              </span>
            </p>
          </>
        )}
      </EmptyState>
      {!info.isPending && (
        <div className="mt-6 flex flex-col gap-3">
          <FormError message={claim.isError ? errorMessage(claim.error) : undefined} />
          <Button className="w-full" loading={claim.isPending} onClick={() => claim.mutate()}>
            Vincular este PC
          </Button>
        </div>
      )}
    </CenteredPage>
  );
}
