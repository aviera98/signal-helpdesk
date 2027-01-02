import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bell, CheckCheck, Radio } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import {
  getNotificationsApi,
  markAllNotificationsReadApi,
  markNotificationReadApi,
} from '@/features/notifications/notificationsApi';
import { useRealtime } from '@/features/realtime/RealtimeContext';
import { cn } from '@/lib/utils';

/**
 * Header status indicator showing live SignalR WebSocket connectivity alongside the
 * persistent in-app notification popover (unread counter, click-to-navigate, and mark-all-read).
 */
export function NotificationBell() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { connectionState } = useRealtime();
  const [open, setOpen] = useState(false);

  const notificationsQuery = useQuery({
    queryKey: ['notifications'],
    queryFn: () => getNotificationsApi(20),
  });

  const markReadMutation = useMutation({
    mutationFn: markNotificationReadApi,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const markAllMutation = useMutation({
    mutationFn: markAllNotificationsReadApi,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const unreadCount = notificationsQuery.data?.unreadCount ?? 0;
  const items = notificationsQuery.data?.items ?? [];

  return (
    <div className="relative flex items-center gap-2">
      <span
        title={t(`realtime.status.${connectionState}`)}
        className={cn(
          'inline-flex items-center gap-1 rounded-full border border-border px-2 py-0.5 text-xs',
          connectionState === 'connected'
            ? 'text-emerald-600 dark:text-emerald-400'
            : 'text-muted-foreground',
        )}
      >
        <Radio
          className={cn('h-3 w-3', connectionState === 'connected' && 'animate-pulse')}
          aria-hidden="true"
        />
        <span className="hidden sm:inline">{t(`realtime.status.${connectionState}`)}</span>
      </span>

      <Button
        type="button"
        variant="outline"
        size="icon"
        aria-label={t('notifications.bellLabel')}
        onClick={() => setOpen((prev) => !prev)}
        className="relative"
      >
        <Bell className="h-4 w-4" aria-hidden="true" />
        {unreadCount > 0 && (
          <span
            data-testid="unread-notifications-badge"
            className="absolute -right-1 -top-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-destructive px-1 text-[10px] font-bold text-destructive-foreground"
          >
            {unreadCount > 9 ? '9+' : unreadCount}
          </span>
        )}
      </Button>

      {open && (
        <div className="absolute right-0 top-11 z-50 w-80 rounded-xl border border-border bg-card shadow-lg">
          <div className="flex items-center justify-between border-b border-border px-4 py-3">
            <span className="text-sm font-semibold">{t('notifications.title')}</span>
            {unreadCount > 0 && (
              <Button
                type="button"
                variant="ghost"
                size="sm"
                className="h-7 px-2 text-xs"
                onClick={() => markAllMutation.mutate()}
              >
                <CheckCheck className="h-3.5 w-3.5" aria-hidden="true" />
                <span>{t('notifications.markAllRead')}</span>
              </Button>
            )}
          </div>

          <div className="max-h-80 divide-y divide-border overflow-y-auto">
            {items.length === 0 ? (
              <div className="p-5 text-center text-xs text-muted-foreground">
                {t('notifications.empty')}
              </div>
            ) : (
              items.map((item) => (
                <button
                  key={item.id}
                  type="button"
                  onClick={() => {
                    if (!item.isRead) {
                      markReadMutation.mutate(item.id);
                    }
                    setOpen(false);
                    if (item.ticketId) {
                      navigate(`/tickets/${item.ticketId}`);
                    }
                  }}
                  className={cn(
                    'flex w-full flex-col items-start gap-0.5 px-4 py-3 text-left text-xs transition-colors hover:bg-accent cursor-pointer',
                    !item.isRead && 'bg-primary/5',
                  )}
                >
                  <div className="flex w-full items-center justify-between gap-2">
                    <span className="font-semibold text-foreground">{item.title}</span>
                    {!item.isRead && <span className="h-2 w-2 rounded-full bg-primary" />}
                  </div>
                  <span className="line-clamp-2 text-muted-foreground">{item.message}</span>
                </button>
              ))
            )}
          </div>
        </div>
      )}
    </div>
  );
}
