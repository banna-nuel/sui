import { Link } from 'react-router';
import { Clock } from 'lucide-react';
import { Card } from '../components/Card';
import { formatRelativeTime } from '../lib/format';
import { useActivity } from './useActivity';

const RECENT_COUNT = 5;

/** Las últimas 5 entradas, con "Ver todo" hacia /panel/actividad. */
export function RecentActivity() {
  const activity = useActivity();
  const items = (activity.data?.pages[0]?.items ?? []).slice(0, RECENT_COUNT);

  return (
    <Card
      title="Actividad reciente"
      icon={<Clock className="size-4" strokeWidth={1.75} aria-hidden />}
      actions={
        <Link
          to="/panel/actividad"
          className="sui-focus rounded font-serif text-lg italic text-sui-lime-300 underline-offset-4 hover:underline"
        >
          {/* El nombre accesible empieza por el texto visible (WCAG 2.5.3): "Ver todo en Actividad". */}
          Ver todo<span className="sr-only"> en Actividad</span>
        </Link>
      }
    >
      {activity.isPending ? (
        <p className="text-sm text-sui-text-muted">Cargando</p>
      ) : items.length === 0 ? (
        <p className="text-sm text-sui-text-muted">Aún no hay actividad.</p>
      ) : (
        <ol className="divide-y divide-sui-moss-800" data-testid="activity-list">
          {items.map((item) => (
            <li key={item.id} className="flex items-baseline justify-between gap-4 py-2.5 text-sm">
              <span className="text-sui-text">{item.text}</span>
              <time dateTime={item.occurredAt} className="shrink-0 text-xs text-sui-text-muted">
                {formatRelativeTime(item.occurredAt)}
              </time>
            </li>
          ))}
        </ol>
      )}
    </Card>
  );
}
