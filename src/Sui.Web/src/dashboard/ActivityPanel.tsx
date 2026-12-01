import { useInfiniteQuery } from '@tanstack/react-query';
import { Clock } from 'lucide-react';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { formatRelativeTime } from '../lib/format';
import { fetchActivity, queryKeys } from '../lib/queries';

/** Últimos eventos de la cuenta, del más nuevo al más viejo, con "Cargar más". */
export function ActivityPanel() {
  const activity = useInfiniteQuery({
    queryKey: queryKeys.activity,
    queryFn: ({ pageParam }) => fetchActivity(pageParam),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (lastPage) => lastPage.nextBefore ?? undefined,
  });

  const items = activity.data?.pages.flatMap((page) => page.items) ?? [];

  return (
    <Card title="Actividad reciente" icon={<Clock className="size-4" strokeWidth={1.75} aria-hidden />}>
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
      {activity.hasNextPage && (
        <Button
          variant="ghost"
          loading={activity.isFetchingNextPage}
          onClick={() => void activity.fetchNextPage()}
          className="mt-2 w-full"
        >
          Cargar más
        </Button>
      )}
    </Card>
  );
}
