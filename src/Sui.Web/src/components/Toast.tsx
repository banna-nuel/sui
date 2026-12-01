import { createContext, useCallback, useContext, useRef, useState } from 'react';
import type { ReactNode } from 'react';
import { Check, TriangleAlert } from 'lucide-react';

type Tone = 'info' | 'error';

interface ToastItem {
  id: number;
  message: string;
  tone: Tone;
}

type ShowToast = (message: string, tone?: Tone) => void;

const ToastContext = createContext<ShowToast>(() => {});

/** Avisos breves abajo y al centro. Se anuncian con una región aria-live. */
export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([]);
  const nextId = useRef(0);

  const show = useCallback<ShowToast>((message, tone = 'info') => {
    const id = ++nextId.current;
    setToasts((current) => [...current, { id, message, tone }]);
    setTimeout(() => setToasts((current) => current.filter((toast) => toast.id !== id)), 4500);
  }, []);

  return (
    <ToastContext.Provider value={show}>
      {children}
      <div
        role="status"
        aria-live="polite"
        className="pointer-events-none fixed inset-x-0 bottom-4 z-50 flex flex-col items-center gap-2 px-4"
      >
        {toasts.map((toast) => (
          <div
            key={toast.id}
            className={`sui-enter flex max-w-md items-center gap-2 rounded-xl border bg-sui-moss-900 px-4 py-3 text-sm text-sui-text shadow-lg ${toast.tone === 'error' ? 'border-sui-error/60' : 'border-sui-moss-600'}`}
          >
            {toast.tone === 'error' ? (
              <TriangleAlert className="size-4 shrink-0 text-sui-error" strokeWidth={1.75} aria-hidden />
            ) : (
              <Check className="size-4 shrink-0 text-sui-glow" strokeWidth={1.75} aria-hidden />
            )}
            {toast.message}
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast(): ShowToast {
  return useContext(ToastContext);
}
