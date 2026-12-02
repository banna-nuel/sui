import { useEffect } from 'react';
import { useLocation } from 'react-router';
import { Accordion } from '../components/Accordion';
import type { AccordionItem } from '../components/Accordion';
import { ButtonLink } from '../components/Button';
import { CtaBlock } from '../components/CtaBlock';
import { PageIntro } from '../components/PageIntro';
import { PageShell } from '../components/PageShell';
import { Accent } from '../components/SectionHeader';
import { Badge } from '../components/StatusIndicator';
import { useAuth } from '../auth/AuthProvider';

/* Respuestas verificadas con el comportamiento real (docs/ARQUITECTURA.md y docs/COMO-EJECUTAR.md). */

const strong = 'font-medium text-sui-text';

const FIRST_STEPS: AccordionItem[] = [
  {
    id: 'vincular',
    question: '¿Cómo vinculo mi PC?',
    answer: (
      <>
        <p>
          Abre el agente de Sui en tu PC con Windows. La primera vez se registra y abre tu navegador en la página{' '}
          <span className={strong}>Vincular este PC</span>.
        </p>
        <p>
          Inicia sesión si hace falta y pulsa <span className={strong}>Vincular este PC</span>. En unos segundos el panel lo
          muestra <span className={strong}>En línea</span>.
        </p>
      </>
    ),
  },
  {
    id: 'emparejar',
    question: '¿Cómo emparejo mi celular?',
    answer: (
      <>
        <p>
          Con tu PC en línea, ve al panel y, en el paso 2, pulsa <span className={strong}>Obtener código</span>. Verás un
          código de 8 caracteres y un QR, que vencen a los 5 minutos y sirven una sola vez.
        </p>
        <p>
          El código se canjea desde la app de Sui en tu celular. <Badge>App para Android: próximamente</Badge>
        </p>
      </>
    ),
  },
  {
    id: 'desconectar-celular',
    question: '¿Cómo desconecto mi celular?',
    answer: (
      <p>
        En el panel, en el paso 2, pulsa <span className={strong}>Desconectar</span>. Para cortar todos tus celulares a la
        vez, usa <span className={strong}>Desconectar todo</span> en la tarjeta Tu PC.
      </p>
    ),
  },
  {
    id: 'desvincular',
    question: '¿Cómo desvinculo mi PC?',
    answer: (
      <p>
        En la tarjeta Tu PC, pulsa <span className={strong}>Desvincular este PC</span> y confírmalo. El PC se quita de tu
        cuenta, se desconectan sus celulares y el agente vuelve a esperar: para usarlo otra vez, vincúlalo desde la página que
        abre.
      </p>
    ),
  },
];

const TROUBLESHOOTING: AccordionItem[] = [
  {
    id: 'codigo-vencido',
    question: 'El código venció',
    answer: (
      <p>
        Los códigos valen 5 minutos y sirven una sola vez. Pulsa <span className={strong}>Obtener otro código</span>. Si se
        falla 5 veces en 15 minutos, el canje se bloquea hasta que pasa ese tiempo.
      </p>
    ),
  },
  {
    id: 'sin-conexion',
    question: '¿Qué significa "Sin conexión"?',
    answer: (
      <>
        <p>
          Que el agente no está conectado al servidor: el PC está apagado o suspendido, nadie ha iniciado sesión en Windows,
          el agente está cerrado o no hay internet. Mientras tanto no puedes obtener códigos.
        </p>
        <p>Abre el agente de Sui: se reconecta solo y vuelve a intentarlo cada vez con más calma, hasta una vez por minuto.</p>
      </>
    ),
  },
  {
    id: 'en-pausa',
    question: '¿Qué significa "En pausa"?',
    answer: (
      <p>
        Que pausaste el agente desde el panel. En pausa no se pueden emparejar celulares y el PC no acepta órdenes. Pulsa{' '}
        <span className={strong}>Reanudar</span> para volver.
      </p>
    ),
  },
  {
    id: 'enlace-vincular',
    question: 'El enlace para vincular no funciona',
    answer: (
      <p>
        Cada enlace sirve una vez y vence a los 10 minutos. El agente abre uno nuevo cuando vence (como máximo 3 veces por
        hora). Si no lo ves, cierra el agente y vuelve a abrirlo.
      </p>
    ),
  },
  {
    id: 'registros',
    question: '¿Dónde están los registros del agente?',
    answer: (
      <>
        <p>
          En <code className="font-mono text-sui-text">%LOCALAPPDATA%\Sui\logs</code>, un archivo por día (
          <code className="font-mono text-sui-text">agent-AAAAMMDD.log</code>) que se guarda 7 días.
        </p>
        <p>
          El estado del agente está en <code className="font-mono text-sui-text">%LOCALAPPDATA%\Sui\agent</code>. Ni los
          registros ni el estado guardan tu contraseña ni el secreto del PC sin cifrar.
        </p>
      </>
    ),
  },
];

export function HelpPage() {
  const { status } = useAuth();
  const { hash } = useLocation();
  const target = decodeURIComponent(hash.replace('#', ''));

  // Enlaces a una pregunta (/ayuda#vincular): se abre y se lleva a la vista.
  useEffect(() => {
    if (target) {
      document.getElementById(target)?.scrollIntoView({ block: 'start' });
    }
  }, [target]);

  return (
    <PageShell nav="public">
      <PageIntro
        eyebrow="Ayuda"
        title={
          <>
            ¿En qué te <Accent tone="lime">ayudamos</Accent>?
          </>
        }
        lead="Respuestas cortas, comprobadas con lo que Sui hace hoy."
      />
      <div className="sui-container">
        <HelpGroup id="primeros-pasos" title="Primeros pasos" tagline="Del PC al celular." items={FIRST_STEPS} target={target} />
        <HelpGroup id="si-algo-falla" title="Si algo no va" tagline="Qué hacer, sin vueltas." items={TROUBLESHOOTING} target={target} />
      </div>
      <div className="sui-container pb-20 pt-8 sm:pb-28">
        <CtaBlock
          title={status === 'authenticated' ? 'Vuelve a tu panel.' : '¿Empezamos?'}
          text={
            status === 'authenticated'
              ? 'Desde el panel sigues cada paso y ves, en vivo, cómo está tu PC.'
              : 'Crea tu cuenta y vincula tu PC: el panel te guía paso a paso.'
          }
          action={
            status === 'authenticated' ? (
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

function HelpGroup({ id, title, tagline, items, target }: { id: string; title: string; tagline: string; items: AccordionItem[]; target: string }) {
  const initiallyOpen = items.some((item) => item.id === target) ? target : undefined;

  return (
    <section aria-labelledby={id} className="sui-grid border-t border-sui-moss-800 py-12 sm:py-16">
      <div className="col-span-4 md:col-span-8 lg:col-span-4">
        <h2 id={id} className="text-3xl font-bold tracking-[-0.03em] text-sui-text sm:text-4xl">
          {title}
        </h2>
        <p className="mt-2 font-serif text-xl italic text-sui-cream">{tagline}</p>
      </div>
      <div className="col-span-4 md:col-span-8 lg:col-span-8">
        <Accordion items={items} initiallyOpen={initiallyOpen} />
      </div>
    </section>
  );
}
