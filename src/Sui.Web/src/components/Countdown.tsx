import { useEffect, useRef, useState } from 'react';
import { Clock } from 'lucide-react';
import { formatCountdown } from '../lib/format';

const timeOfDay = new Intl.DateTimeFormat('es', { hour: '2-digit', minute: '2-digit' });

/**
 * "El código vence en 04:32". El número que cambia cada segundo está oculto para los lectores
 * de pantalla; ellos oyen una sola vez la hora de vencimiento.
 */
export function Countdown({ expiresAt, onExpire }: { expiresAt: string; onExpire?: () => void }) {
  const target = Date.parse(expiresAt);
  const [now, setNow] = useState(() => Date.now());
  const onExpireRef = useRef(onExpire);
  onExpireRef.current = onExpire;

  const expired = now >= target;

  useEffect(() => {
    if (expired) {
      onExpireRef.current?.();
      return;
    }

    const timer = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(timer);
  }, [expired]);

  return (
    <p className="flex items-center gap-2 text-sm text-sui-text-muted">
      <Clock className="size-4" strokeWidth={1.75} aria-hidden />
      <span aria-hidden>
        El código vence en{' '}
        <span className="font-mono tabular-nums text-sui-text" data-testid="countdown">
          {formatCountdown(target - now)}
        </span>
      </span>
      <span className="sr-only">El código vence a las {timeOfDay.format(target)}</span>
    </p>
  );
}
