/* eslint-disable react-refresh/only-export-components */
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { useQueryClient } from '@tanstack/react-query';
import {
  createContext,
  type ReactNode,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useAuth } from '@/features/auth/AuthContext';
import { loadAuthSession } from '@/features/auth/authStorage';
import type {
  NotificationItem,
  RealtimeConnectionState,
  TicketCommentRealtimePayload,
  TicketPresenceUpdatedPayload,
  TicketPresenceViewer,
  TicketTypingPayload,
  TicketUpdatedRealtimePayload,
} from '@/types/realtime';

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? '';

export interface RealtimeToast {
  id: string;
  ticketId: string | null;
  type: string;
  title: string;
  message: string;
}

interface RealtimeContextValue {
  connectionState: RealtimeConnectionState;
  presenceByTicket: Record<string, TicketPresenceViewer[]>;
  typingByTicket: Record<string, Array<{ userId: string; fullName: string }>>;
  toasts: RealtimeToast[];
  dismissToast: (id: string) => void;
  joinTicketRoom: (ticketId: string) => Promise<void>;
  leaveTicketRoom: (ticketId: string) => Promise<void>;
  notifyTyping: (ticketId: string, isTyping: boolean, isInternal?: boolean) => void;
}

const RealtimeContext = createContext<RealtimeContextValue>({
  connectionState: 'disconnected',
  presenceByTicket: {},
  typingByTicket: {},
  toasts: [],
  dismissToast: () => undefined,
  joinTicketRoom: async () => undefined,
  leaveTicketRoom: async () => undefined,
  notifyTyping: () => undefined,
});

/**
 * Manages the authenticated SignalR WebSocket connection (`/hubs/helpdesk`), live ticket room
 * presence/typing state, and floating notification toasts.
 *
 * Rather than manually mutating paginated/filtered arrays in client state, server push events
 * (`TicketCreated`, `TicketUpdated`, `DashboardInvalidated`, `NotificationReceived`) invalidate
 * TanStack Query keys so the UI always stays consistent with backend RBAC and pagination.
 */
export function RealtimeProvider({ children }: { children: ReactNode }) {
  const { isAuthenticated, user } = useAuth();
  const queryClient = useQueryClient();

  const connectionRef = useRef<HubConnection | null>(null);
  const [connectionState, setConnectionState] = useState<RealtimeConnectionState>('disconnected');
  const [presenceByTicket, setPresenceByTicket] = useState<Record<string, TicketPresenceViewer[]>>(
    {},
  );
  const [typingByTicket, setTypingByTicket] = useState<
    Record<string, Array<{ userId: string; fullName: string }>>
  >({});
  const [toasts, setToasts] = useState<RealtimeToast[]>([]);

  const dismissToast = useCallback((id: string) => {
    setToasts((prev) => prev.filter((item) => item.id !== id));
  }, []);

  useEffect(() => {
    if (!isAuthenticated || !user || import.meta.env.MODE === 'test') {
      return;
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/helpdesk`, {
        accessTokenFactory: () => loadAuthSession()?.accessToken ?? '',
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .configureLogging(LogLevel.Warning)
      .build();

    connection.onreconnecting(() => setConnectionState('reconnecting'));
    // On automatic reconnect after transient network drops or PaaS wake-ups, resync core queries.
    connection.onreconnected(() => {
      setConnectionState('connected');
      void queryClient.invalidateQueries({ queryKey: ['tickets'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
      void queryClient.invalidateQueries({ queryKey: ['notifications'] });
    });
    connection.onclose(() => setConnectionState('disconnected'));

    connection.on('TicketCreated', () => {
      void queryClient.invalidateQueries({ queryKey: ['tickets'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    });

    connection.on('DashboardInvalidated', () => {
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    });

    connection.on('SlaAlert', () => {
      void queryClient.invalidateQueries({ queryKey: ['tickets'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    });

    connection.on('TicketUpdated', (payload: TicketUpdatedRealtimePayload) => {
      void queryClient.invalidateQueries({ queryKey: ['tickets'] });
      void queryClient.invalidateQueries({ queryKey: ['ticket', payload.ticketId] });
      void queryClient.invalidateQueries({ queryKey: ['ticket-activities', payload.ticketId] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    });

    connection.on('TicketCommentAdded', (payload: TicketCommentRealtimePayload) => {
      void queryClient.invalidateQueries({ queryKey: ['ticket-comments', payload.ticketId] });
      void queryClient.invalidateQueries({ queryKey: ['ticket', payload.ticketId] });
      void queryClient.invalidateQueries({ queryKey: ['ticket-activities', payload.ticketId] });
      setTypingByTicket((prev) => {
        const existing = prev[payload.ticketId];
        if (!existing?.length) {
          return prev;
        }
        return {
          ...prev,
          [payload.ticketId]: existing.filter((u) => u.userId !== payload.authorId),
        };
      });
    });

    connection.on('NotificationReceived', (notification: NotificationItem) => {
      void queryClient.invalidateQueries({ queryKey: ['notifications'] });
      const toast: RealtimeToast = {
        id: notification.id,
        ticketId: notification.ticketId,
        type: notification.type,
        title: notification.title,
        message: notification.message,
      };
      setToasts((prev) => [toast, ...prev].slice(0, 4));
      window.setTimeout(() => {
        setToasts((prev) => prev.filter((item) => item.id !== toast.id));
      }, 6000);
    });

    connection.on('TicketPresenceUpdated', (payload: TicketPresenceUpdatedPayload) => {
      setPresenceByTicket((prev) => ({
        ...prev,
        [payload.ticketId]: payload.viewers,
      }));
    });

    connection.on('UserTyping', (payload: TicketTypingPayload) => {
      setTypingByTicket((prev) => {
        const existing = prev[payload.ticketId] ?? [];
        const filtered = existing.filter((u) => u.userId !== payload.userId);
        return {
          ...prev,
          [payload.ticketId]: payload.isTyping
            ? [...filtered, { userId: payload.userId, fullName: payload.fullName }]
            : filtered,
        };
      });
    });

    connectionRef.current = connection;

    let disposed = false;
    void connection
      .start()
      .then(() => {
        if (!disposed) {
          setConnectionState('connected');
        }
      })
      .catch(() => {
        if (!disposed) {
          setConnectionState('disconnected');
        }
      });

    return () => {
      disposed = true;
      connectionRef.current = null;
      setConnectionState('disconnected');
      setPresenceByTicket({});
      setTypingByTicket({});
      void connection.stop();
    };
  }, [isAuthenticated, user, queryClient]);

  const joinTicketRoom = useCallback(async (ticketId: string) => {
    const conn = connectionRef.current;
    if (!conn || conn.state !== HubConnectionState.Connected) {
      return;
    }
    try {
      const viewers = await conn.invoke<TicketPresenceViewer[]>('JoinTicketRoom', ticketId);
      setPresenceByTicket((prev) => ({ ...prev, [ticketId]: viewers ?? [] }));
    } catch {
      // Ignore transient room join errors
    }
  }, []);

  const leaveTicketRoom = useCallback(async (ticketId: string) => {
    const conn = connectionRef.current;
    if (!conn || conn.state !== HubConnectionState.Connected) {
      return;
    }
    try {
      await conn.invoke('LeaveTicketRoom', ticketId);
    } catch {
      // Ignore cleanup errors on disconnect
    }
  }, []);

  const notifyTyping = useCallback((ticketId: string, isTyping: boolean, isInternal = false) => {
    const conn = connectionRef.current;
    if (!conn || conn.state !== HubConnectionState.Connected) {
      return;
    }
    void conn.invoke('NotifyTyping', ticketId, isTyping, isInternal).catch(() => undefined);
  }, []);

  const value = useMemo<RealtimeContextValue>(
    () => ({
      connectionState,
      presenceByTicket,
      typingByTicket,
      toasts,
      dismissToast,
      joinTicketRoom,
      leaveTicketRoom,
      notifyTyping,
    }),
    [
      connectionState,
      presenceByTicket,
      typingByTicket,
      toasts,
      dismissToast,
      joinTicketRoom,
      leaveTicketRoom,
      notifyTyping,
    ],
  );

  return <RealtimeContext.Provider value={value}>{children}</RealtimeContext.Provider>;
}

export function useRealtime(): RealtimeContextValue {
  return useContext(RealtimeContext);
}
