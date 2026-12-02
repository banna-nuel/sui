import { useState } from 'react';
import { Clock, ListFilter } from 'lucide-react';
import { Button } from '../components/Button';
import { EmptyState } from '../components/EmptyState';
import { PanelTitle } from '../components/PageIntro';
import { Accent } from '../components/SectionHeader';
import { ACTIVITY_FILTERS, CATEGORY_LABELS, categoryOf, filterActivity, formatClock, groupByDay } from '../lib/activity';
import type { ActivityFilter } from '../lib/activity';
import { RealtimeNotice } from './RealtimeNotice';
import { useActivity } from './useActivity';

/** Historial completo: agrupado por día, con filtros por tipo y "Cargar más". Se actualiza en vivo. */
export function ActivityPage() {
  const [filter, setFilter] = useState<ActivityFilter>('all');
  const activity = useActivity();
  const items = activity.data?.pages.flatMap((page) => page.items) ?? [];
  const days = groupByDay(filterActivity(items, filter));

  return (
    <div className="sui-container pb-20 pt-10 sm:pt-14">
      <PanelTitle
        eyebrow="Historial"
        title={
          <>
            Tu <Accent>actividad</Accent>
          </>
        }
        lead="Todo lo que pasó en tu cuenta, del más nuevo al más viejo."
      />
      <RealtimeNotice />

      <div role="group" aria-label="Filtrar la actividad por tipo" className="sui-scroll-x -mx-1 mt-10 px-1">
        <div className="flex w-max gap-2 py-1">
          {ACTIVITY_FILTERS.map((option) => {
            const active = filter === option.id;
            return (
              <button
                key={option.id}
                type="button"
                aria-pressed={active}
                onClick={() => setFilter(option.id)}
                className={`sui-focus inline-flex h-10 items-center whitespace-nowrap rounded-full px-4 text-sm font-medium transition-colors duration-200 ${
                  active
                    ? 'bg-sui-lime-300 text-sui-black'
                    : 'border border-sui-moss-700 text-sui-text-muted hover:border-sui-moss-600 hover:text-sui-text'
                }`}
              >
                {option.label}
              </button>
            );
          })}
        </div>
      </div>

      <div className="mt-8 max-w-4xl" data-testid="activity-days" aria-live="polite" aria-busy={activity.isPending}>
        {activity.isPending ? (
          <p className="text-sm text-sui-text-muted">Cargando</p>
        ) : items.length === 0 ? (
          <div className="rounded-[18px] border border-sui-moss-700 bg-sui-moss-950 p-6 sm:p-8">
            <EmptyState icon={<Clock className="size-6 text-sui-leaf-500" strokeWidth={1.5} aria-hidden />} title="Aún no hay actividad">
              <p>Cuando inicies sesión, vincules tu PC o emparejes tu celular, lo verás aquí.</p>
            </EmptyState>
          </div>
        ) : days.length === 0 ? (
          <div className="rounded-[18px] border border-sui-moss-700 bg-sui-moss-950 p-6 sm:p-8">
            <EmptyState
              icon={<ListFilter className="size-6 text-sui-leaf-500" strokeWidth={1.5} aria-hidden />}
              title="Nada de este tipo por ahora"
              actions={
                <Button variant="secondary" onClick={() => setFilter('all')}>
                  Ver todo
                </Button>
              }
            >
              <p>
                {activity.hasNextPage
                  ? 'Puede haber eventos de este tipo más antiguos: pulsa "Cargar más" para buscarlos.'
                  : 'No hay eventos de este tipo en tu historial.'}
              </p>
            </EmptyState>
          </div>
        ) : (
          days.map((day) => (
            <section key={day.key} aria-labelledby={`dia-${day.key}`} className="border-t border-sui-moss-800 py-6 first:border-t-0 first:pt-0">
              <h2 id={`dia-${day.key}`} className="mb-2 font-serif text-2xl italic text-sui-cream">
                {day.label}
              </h2>
              <ol className="divide-y divide-sui-moss-800">
                {day.items.map((item) => (
                  <li key={item.id} className="flex items-baseline justify-between gap-4 py-3 text-sm">
                    <span className="text-sui-text">{item.text}</span>
                    <span className="flex shrink-0 items-baseline gap-4">
                      <span className="hidden text-xs text-sui-text-muted sm:inline">{CATEGORY_LABELS[categoryOf(item.type)]}</span>
                      <time dateTime={item.occurredAt} className="font-mono text-xs text-sui-text-muted">
                        {formatClock(item.occurredAt)}
                      </time>
                    </span>
                  </li>
                ))}
              </ol>
            </section>
          ))
        )}

        {activity.hasNextPage ? (
          <Button
            variant="secondary"
            loading={activity.isFetchingNextPage}
            onClick={() => void activity.fetchNextPage()}
            className="mt-6 w-full sm:w-auto"
          >
            Cargar más
          </Button>
        ) : (
          items.length > 0 && <p className="mt-8 text-center font-serif text-xl italic text-sui-text-muted">Eso es todo por ahora.</p>
        )}
      </div>
    </div>
  );
}
