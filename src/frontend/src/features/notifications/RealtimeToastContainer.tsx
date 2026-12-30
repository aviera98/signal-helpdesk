import { BellRing, X } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useRealtime } from '@/features/realtime/RealtimeContext';

export function RealtimeToastContainer() {
  const { toasts, dismissToast } = useRealtime();
  const navigate = useNavigate();

  if (toasts.length === 0) {
    return null;
  }

  return (
    <div className="fixed bottom-4 right-4 z-50 flex w-80 flex-col gap-2">
      {toasts.map((toast) => (
        <div
          key={toast.id}
          className="flex items-start gap-3 rounded-xl border border-border bg-card p-3.5 text-sm shadow-lg"
        >
          <BellRing className="mt-0.5 h-4 w-4 shrink-0 text-primary" aria-hidden="true" />
          <button
            type="button"
            className="min-w-0 flex-1 text-left cursor-pointer"
            onClick={() => {
              dismissToast(toast.id);
              if (toast.ticketId) {
                navigate(`/tickets/${toast.ticketId}`);
              }
            }}
          >
            <div className="truncate font-semibold text-foreground">{toast.title}</div>
            <div className="line-clamp-2 text-xs text-muted-foreground">{toast.message}</div>
          </button>
          <button
            type="button"
            aria-label="Dismiss notification"
            onClick={() => dismissToast(toast.id)}
            className="text-muted-foreground hover:text-foreground cursor-pointer"
          >
            <X className="h-4 w-4" aria-hidden="true" />
          </button>
        </div>
      ))}
    </div>
  );
}
