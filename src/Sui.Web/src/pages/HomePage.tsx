import { ArrowRight, Check, Hand, KeyRound, Smartphone, TimerReset } from 'lucide-react';
import hero from '../assets/tulipan-hero.webp';
import { useAuth } from '../auth/AuthProvider';
import { ButtonLink } from '../components/Button';
import { CtaBlock } from '../components/CtaBlock';
import { FeatureCard } from '../components/FeatureCard';
import { PageShell } from '../components/PageShell';
import { Accent, Eyebrow, SectionHeader } from '../components/SectionHeader';
import { Badge } from '../components/StatusIndicator';
import { StepCard } from '../components/StepCard';

const icon = 'size-5';

/** Inicio: qué es Sui, cómo funciona y qué te protege hoy. Sin promesas de lo que no existe. */
export function HomePage() {
  const { status } = useAuth();
  const signedIn = status === 'authenticated';

  return (
    <PageShell>
      <Hero signedIn={signedIn} />
      <HowItWorks />
      <SecurityFirst />
      <WhatWorksToday />
      <div className="sui-container pb-20 sm:pb-28">
        <CtaBlock
          title="Tu PC te está esperando."
          text="Crea tu cuenta, abre el agente en tu PC y vincúlalo. Todo lo demás lo ves en el panel."
          action={
            signedIn ? (
              <ButtonLink to="/panel" variant="dark">
                Ir al panel
              </ButtonLink>
            ) : (
              <ButtonLink to="/registro" variant="dark">
                Crear cuenta
              </ButtonLink>
            )
          }
        />
      </div>
    </PageShell>
  );
}

function Hero({ signedIn }: { signedIn: boolean }) {
  return (
    <section aria-labelledby="inicio-titulo" className="relative isolate overflow-hidden">
      <img
        src={hero}
        alt=""
        fetchPriority="high"
        className="absolute inset-0 -z-10 h-full w-full object-cover object-[50%_6%] md:object-[78%_30%]"
      />
      <div
        aria-hidden="true"
        className="absolute inset-0 -z-10 bg-gradient-to-t from-black via-black/80 to-black/5 md:bg-gradient-to-r md:from-black md:via-black/75 md:to-black/0"
      />
      {/* Fundido inferior: la imagen se funde con la sección siguiente, sin borde recto. */}
      <div aria-hidden="true" className="absolute inset-x-0 bottom-0 -z-10 h-48 bg-gradient-to-t from-black to-transparent" />
      <div className="sui-container flex min-h-[40rem] flex-col justify-end pb-14 pt-56 sm:pb-20 md:min-h-[44rem] md:justify-center md:pt-24 lg:min-h-[47rem]">
        <Eyebrow>Tu PC y tu celular, conectados</Eyebrow>
        <h1
          id="inicio-titulo"
          className="max-w-4xl text-[clamp(2.9rem,8.6vw,7.25rem)] font-extrabold leading-[0.93] tracking-[-0.05em] text-sui-text"
        >
          Tu PC, a <Accent tone="lime">un mensaje</Accent> de distancia.
        </h1>
        <p className="mt-6 max-w-md text-base leading-relaxed text-sui-text-muted sm:text-lg lg:max-w-xl">
          Vincula tu PC con tu cuenta, empareja tu celular con un código de un solo uso y mira desde el panel, en vivo, si tu
          PC está en línea.
        </p>
        <div className="mt-9 flex flex-wrap gap-3">
          {signedIn ? (
            <ButtonLink to="/panel" icon={<ArrowRight className="size-4" strokeWidth={1.75} aria-hidden />}>
              Ir al panel
            </ButtonLink>
          ) : (
            <>
              <ButtonLink to="/registro">Crear cuenta</ButtonLink>
              <ButtonLink to="/login" variant="secondary">
                Iniciar sesión
              </ButtonLink>
            </>
          )}
        </div>
      </div>
    </section>
  );
}

function HowItWorks() {
  return (
    <section aria-labelledby="como-funciona" className="sui-section">
      <div className="sui-container">
        <SectionHeader
          id="como-funciona"
          eyebrow="Cómo funciona"
          title={
            <>
              Tres pasos, <Accent>uno a la vez</Accent>.
            </>
          }
          link={{ to: '/ayuda', label: 'Ver la guía', ariaLabel: 'Ver la guía de ayuda' }}
        />
        <ol className="sui-grid mt-12">
          <li className="col-span-4 md:col-span-4 lg:col-span-4">
            <StepCard
              number={1}
              title="Vincula tu PC"
              description="Abre el agente de Sui en tu PC con Windows. La primera vez te trae a esta web para vincularlo con tu cuenta."
            />
          </li>
          <li className="col-span-4 md:col-span-4 lg:col-span-4">
            <StepCard
              number={2}
              title="Empareja tu celular"
              description="Desde el panel obtienes un código o un QR que sirve una sola vez y vence a los 5 minutos."
            >
              <Badge>App para Android: próximamente</Badge>
            </StepCard>
          </li>
          <li className="col-span-4 md:col-span-8 lg:col-span-4">
            <StepCard number={3} state="locked" title="Chatea con tu PC" description="Pídele cosas a tu PC desde el chat de tu celular." />
          </li>
        </ol>
      </div>
    </section>
  );
}

function SecurityFirst() {
  return (
    <section aria-labelledby="seguridad-primero" className="sui-section pt-0 md:pt-0 lg:pt-0">
      <div className="sui-container">
        <SectionHeader
          id="seguridad-primero"
          eyebrow="Seguridad primero"
          title={
            <>
              Lo que <Accent>ya</Accent> te protege
            </>
          }
          link={{ to: '/seguridad', label: 'Ver todo', ariaLabel: 'Ver todo sobre seguridad' }}
        />
        <ul className="sui-grid mt-12">
          <li className="col-span-4 md:col-span-4 lg:col-span-3">
            <FeatureCard icon={<TimerReset className={icon} strokeWidth={1.75} aria-hidden />} title="Códigos de un solo uso">
              Cada código sirve una vez y vence a los 5 minutos.
            </FeatureCard>
          </li>
          <li className="col-span-4 md:col-span-4 lg:col-span-3">
            <FeatureCard icon={<Smartphone className={icon} strokeWidth={1.75} aria-hidden />} title="Un celular por PC">
              Al emparejar un celular nuevo, el anterior se desconecta.
            </FeatureCard>
          </li>
          <li className="col-span-4 md:col-span-4 lg:col-span-3">
            <FeatureCard icon={<KeyRound className={icon} strokeWidth={1.75} aria-hidden />} title="El secreto se queda en tu PC">
              El agente lo guarda cifrado con tu usuario de Windows; el servidor solo conoce su huella.
            </FeatureCard>
          </li>
          <li className="col-span-4 md:col-span-4 lg:col-span-3">
            <FeatureCard icon={<Hand className={icon} strokeWidth={1.75} aria-hidden />} title="Tú decides">
              Pausa el agente, desconecta tu celular o desvincula el PC cuando quieras.
            </FeatureCard>
          </li>
        </ul>
      </div>
    </section>
  );
}

const STATUS_ROWS: { text: string; ready: boolean }[] = [
  { text: 'Cuenta, inicio de sesión y actividad', ready: true },
  { text: 'Vincular tu PC con el agente de Windows', ready: true },
  { text: 'Panel en vivo: en línea, pausa y desconexión', ready: true },
  { text: 'Códigos y QR de emparejamiento', ready: true },
  { text: 'App de Sui para Android', ready: false },
  { text: 'Chat con tu PC', ready: false },
  { text: 'Instalador del agente y aviso de Windows al vincular', ready: false },
];

function WhatWorksToday() {
  return (
    <section aria-labelledby="que-hay-hoy" className="sui-section border-y border-sui-moss-800 bg-sui-moss-950/70">
      <div className="sui-container sui-grid">
        <div className="col-span-4 md:col-span-8 lg:col-span-4">
          <SectionHeader
            id="que-hay-hoy"
            eyebrow="Sin promesas"
            title={
              <>
                Qué hay <Accent>hoy</Accent>
              </>
            }
          />
          <p className="mt-5 max-w-sm text-sm leading-relaxed text-sui-text-muted">
            Sui se construye por fases. Esto es lo que ya puedes usar y lo que todavía está en camino.
          </p>
        </div>
        <ul className="col-span-4 md:col-span-8 lg:col-span-7 lg:col-start-6" data-testid="status-list">
          {STATUS_ROWS.map((row) => (
            <li key={row.text} className="sui-dashed flex items-center justify-between gap-4 py-4">
              <span className={`text-base ${row.ready ? 'text-sui-text' : 'text-sui-text-muted'}`}>{row.text}</span>
              {row.ready ? (
                <span className="inline-flex shrink-0 items-center gap-1.5 text-sm font-medium text-sui-lime-300">
                  <Check className="size-4" strokeWidth={2} aria-hidden />
                  Disponible
                </span>
              ) : (
                <Badge>Próximamente</Badge>
              )}
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}
