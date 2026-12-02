import type { ReactNode } from 'react';
import {
  ArrowUpRight,
  Ban,
  Cookie,
  EyeOff,
  History,
  KeyRound,
  LockKeyhole,
  MessageSquare,
  Pause,
  RefreshCw,
  ShieldCheck,
  Smartphone,
  TimerReset,
  Unplug,
} from 'lucide-react';
import { ButtonLink } from '../components/Button';
import { CtaBlock } from '../components/CtaBlock';
import { PageIntro } from '../components/PageIntro';
import { PageShell } from '../components/PageShell';
import { Accent } from '../components/SectionHeader';
import { Badge } from '../components/StatusIndicator';

interface Protection {
  icon: ReactNode;
  title: string;
  text: string;
}

const iconClass = 'mt-0.5 size-5 shrink-0 text-sui-lime-300';

/** Solo lo implementado hoy (ver docs/ARQUITECTURA.md); lo previsto va como "Próximamente". */
const GROUPS: { id: string; title: string; tagline: string; items: Protection[] }[] = [
  {
    id: 'tu-cuenta',
    title: 'Tu cuenta',
    tagline: 'Lo básico, bien hecho.',
    items: [
      {
        icon: <KeyRound className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Tu contraseña no se guarda',
        text: 'Solo se guarda una huella de tu contraseña (PBKDF2), nunca la contraseña misma.',
      },
      {
        icon: <Cookie className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Sesión fuera del alcance de los scripts',
        text: 'En la web, la sesión larga vive en una cookie HttpOnly y SameSite=Strict: ningún script de la página puede leerla.',
      },
      {
        icon: <RefreshCw className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Llaves que caducan',
        text: 'El acceso dura 15 minutos y se renueva solo. Si alguien reutiliza una renovación ya gastada, Sui cierra esa sesión.',
      },
    ],
  },
  {
    id: 'tu-pc',
    title: 'Tu PC',
    tagline: 'Tu PC sale; nadie entra.',
    items: [
      {
        icon: <ArrowUpRight className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Conexión hacia fuera',
        text: 'El agente se conecta al servidor de Sui. Tu PC no abre puertos.',
      },
      {
        icon: <LockKeyhole className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'El secreto se queda cifrado en tu equipo',
        text: 'El agente guarda su secreto cifrado con tu usuario de Windows (DPAPI). El servidor solo conoce su huella.',
      },
      {
        icon: <ShieldCheck className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Siempre por https',
        text: 'Fuera de tu propio equipo, el agente solo habla con el servidor por https.',
      },
      {
        icon: <Pause className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Tú lo pausas',
        text: 'Desde el panel puedes pausar el agente o desvincular el PC cuando quieras.',
      },
    ],
  },
  {
    id: 'tu-celular',
    title: 'Tu celular',
    tagline: 'Un código, una vez.',
    items: [
      {
        icon: <TimerReset className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Códigos de un solo uso',
        text: 'Cada código de 8 caracteres sirve una vez y vence a los 5 minutos. Solo se puede pedir con tu PC en línea.',
      },
      {
        icon: <Ban className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Intentos limitados',
        text: 'Tras 5 intentos fallidos en 15 minutos, el canje se bloquea hasta que pasa ese tiempo, aunque el código sea correcto.',
      },
      {
        icon: <Smartphone className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Un celular por PC',
        text: 'Emparejar un celular nuevo desconecta el anterior.',
      },
      {
        icon: <Unplug className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Desconecta cuando quieras',
        text: 'Desde el panel puedes desconectar tu celular o todos a la vez.',
      },
    ],
  },
  {
    id: 'lo-que-ves',
    title: 'Lo que ves',
    tagline: 'Sin letra pequeña.',
    items: [
      {
        icon: <History className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Actividad de tu cuenta',
        text: 'Inicios de sesión, códigos, pausas y desconexiones aparecen en tu actividad.',
      },
      {
        icon: <EyeOff className={iconClass} strokeWidth={1.75} aria-hidden />,
        title: 'Nada sensible en el historial',
        text: 'Ni contraseñas, ni tokens, ni códigos se guardan en el historial.',
      },
    ],
  },
];

const COMING: string[] = [
  'Chat con tu PC, con una lista de herramientas permitidas',
  'Aviso de Windows cuando se vincula un PC nuevo',
  'App de Sui para Android',
];

export function SecurityPage() {
  return (
    <PageShell>
      <PageIntro
        eyebrow="Seguridad"
        title={
          <>
            Cómo te <Accent tone="lime">protege</Accent> Sui
          </>
        }
        lead="Esto es lo que Sui hace hoy para cuidar tu cuenta, tu PC y tu celular. Lo que todavía no existe va marcado como Próximamente."
      />
      <div className="sui-container">
        {GROUPS.map((group) => (
          <section key={group.id} aria-labelledby={group.id} className="sui-grid border-t border-sui-moss-800 py-12 sm:py-16">
            <div className="col-span-4 md:col-span-3 lg:col-span-4">
              <h2 id={group.id} className="text-3xl font-bold tracking-[-0.03em] text-sui-text sm:text-4xl">
                {group.title}
              </h2>
              <p className="mt-2 font-serif text-xl italic text-sui-cream">{group.tagline}</p>
            </div>
            <ul className="col-span-4 flex flex-col gap-7 md:col-span-5 lg:col-span-7 lg:col-start-6">
              {group.items.map((item) => (
                <li key={item.title} className="flex gap-4">
                  {item.icon}
                  <div>
                    <p className="font-medium text-sui-text">{item.title}</p>
                    <p className="mt-1 text-sm leading-relaxed text-sui-text-muted">{item.text}</p>
                  </div>
                </li>
              ))}
            </ul>
          </section>
        ))}
        <section aria-labelledby="proximamente" className="sui-grid border-t border-sui-moss-800 py-12 sm:py-16">
          <div className="col-span-4 md:col-span-3 lg:col-span-4">
            <h2 id="proximamente" className="text-3xl font-bold tracking-[-0.03em] text-sui-text sm:text-4xl">
              Próximamente
            </h2>
            <p className="mt-2 font-serif text-xl italic text-sui-cream">Lo que viene, dicho claro.</p>
          </div>
          <ul className="col-span-4 md:col-span-5 lg:col-span-7 lg:col-start-6">
            {COMING.map((text) => (
              <li key={text} className="sui-dashed flex items-center justify-between gap-4 py-4">
                <span className="flex items-center gap-3 text-sui-text-muted">
                  <MessageSquare className="size-4 shrink-0 text-sui-leaf-500" strokeWidth={1.75} aria-hidden />
                  {text}
                </span>
                <Badge>Próximamente</Badge>
              </li>
            ))}
          </ul>
        </section>
      </div>
      <div className="sui-container pb-20 pt-8 sm:pb-28">
        <CtaBlock
          title="¿Dudas? Te guiamos."
          text="La ayuda explica cada paso y qué hacer si algo no funciona."
          action={
            <ButtonLink to="/ayuda" variant="dark">
              Ir a la ayuda
            </ButtonLink>
          }
        />
      </div>
    </PageShell>
  );
}
