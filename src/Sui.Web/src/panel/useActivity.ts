import { useInfiniteQuery } from '@tanstack/react-query';
import { fetchActivity, queryKeys } from '../lib/queries';

/** Actividad paginada (la comparten el Resumen y la página de Actividad; el hub la invalida). */
export function useActivity() {
  return useInfiniteQuery({
    queryKey: queryKeys.activity,
    queryFn: ({ pageParam }) => fetchActivity(pageParam),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (lastPage) => lastPage.nextBefore ?? undefined,
  });
}
