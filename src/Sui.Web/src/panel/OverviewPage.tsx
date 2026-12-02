import { useQuery } from '@tanstack/react-query';
import { CircleHelp } from 'lucide-react';
import { ButtonLink } from '../components/Button';
import { PanelTitle } from '../components/PageIntro';
import { Accent } from '../components/SectionHeader';
import { StepCard } from '../components/StepCard';
import { guideFor, guideLead } from '../lib/guide';
import type { Guide } from '../lib/guide';
import { fetchDevices, pickPrimaryDevice, queryKeys } from '../lib/queries';
import type { DeviceOverview } from '../lib/queries';
import { DeviceCard } from './DeviceCard';
import { PairingStep } from './PairingStep';
import { RealtimeNotice } from './RealtimeNotice';
import { RecentActivity } from './RecentActivity';

/**
 * Resumen del panel: una guía de tres pasos con una sola acción principal a la vez, la tarjeta
 * "Tu PC" al lado (debajo en móvil) y la actividad reciente. Todo se actualiza en vivo por el hub.
 */
export function OverviewPage() {
  const devices = useQuery({ queryKey: queryKeys.devices, queryFn: fetchDevices });
  const primary = pickPrimaryDevice(devices.data);
  const guide = guideFor(primary);

  return (
    <div className="sui-container pb-20 pt-10 sm:pt-14">
      <PanelTitle
        eyebrow="Resumen"
        title={
          <>
            Tu <Accent>panel</Accent>
          </>
        }
        lead={devices.isPending ? 'Cargando tu PC.' : guideLead(guide)}
      />
      <RealtimeNotice />
      <div className="sui-grid mt-10 items-start sm:mt-12">
        <section aria-labelledby="guia-titulo" className="col-span-4 md:col-span-8 lg:col-span-8">
          <h2 id="guia-titulo" className="mb-5 text-xs font-medium uppercase tracking-[0.16em] text-sui-text-muted">
            Tus primeros pasos
          </h2>
          {devices.isPending ? (
            <p role="status" className="text-sm text-sui-text-muted">
              Cargando
            </p>
          ) : (
            <ol className="flex flex-col gap-4">
              <li>
                <LinkPcStep guide={guide} overview={primary} />
              </li>
              <li>
                <PairPhoneStep guide={guide} overview={primary} />
              </li>
              <li>
                <StepCard
                  number={3}
                  state={guide.chat}
                  title="Chatea con tu PC"
                  description="Pídele cosas a tu PC desde el chat de tu celular. Llega en una próxima fase."
                />
              </li>
            </ol>
          )}
        </section>
        <div className="col-span-4 grid gap-6 md:col-span-8 md:grid-cols-2 lg:col-span-4 lg:grid-cols-1">
          <DeviceCard overview={primary} />
          <RecentActivity />
        </div>
      </div>
    </div>
  );
}

function LinkPcStep({ guide, overview }: { guide: Guide; overview: DeviceOverview | undefined }) {
  if (guide.link === 'done' && overview) {
    return (
      <StepCard
        number={1}
        state="done"
        title="Vincula tu PC"
        description={
          <>
            <span className="text-sui-text">{overview.device.name}</span> está vinculado a tu cuenta.
          </>
        }
      />
    );
  }

  return (
    <StepCard
      number={1}
      state="current"
      title="Vincula tu PC"
      description="El agente de Sui se instala en tu PC con Windows. La primera vez que lo abres, te trae a esta web para vincularlo con tu cuenta."
    >
      <p className="text-2xl font-semibold tracking-[-0.02em] text-sui-text" data-testid="guide-no-pc">
        Aún no hay un PC vinculado
      </p>
      <p className="mt-2 max-w-md text-sm leading-relaxed text-sui-text-muted">
        Cuando lo vincules, este paso se marca como hecho y pasas a emparejar tu celular.
      </p>
      <ButtonLink to="/ayuda#vincular" className="mt-5" icon={<CircleHelp className="size-4" strokeWidth={1.75} aria-hidden />}>
        Ver cómo vincularlo
      </ButtonLink>
    </StepCard>
  );
}

function PairPhoneStep({ guide, overview }: { guide: Guide; overview: DeviceOverview | undefined }) {
  if (guide.pair === 'pending' || !overview) {
    return (
      <StepCard
        number={2}
        state="pending"
        title="Empareja tu celular"
        description="Cuando tu PC esté vinculado, aquí obtendrás un código para tu celular."
      />
    );
  }

  return (
    <StepCard
      number={2}
      state={guide.pair}
      title="Empareja tu celular"
      description={
        guide.pair === 'done'
          ? 'Tu celular está enlazado con tu PC.'
          : 'Obtén un código o un QR para la app de Sui en tu celular.'
      }
    >
      <PairingStep overview={overview} blocker={guide.blocker} />
    </StepCard>
  );
}
