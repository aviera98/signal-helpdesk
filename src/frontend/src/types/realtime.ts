export type RealtimeConnectionState = 'connected' | 'reconnecting' | 'disconnected';

export interface NotificationItem {
  id: string;
  ticketId: string | null;
  type: string;
  title: string;
  message: string;
  isRead: boolean;
  createdAtUtc: string;
}

export interface NotificationsListResponse {
  items: NotificationItem[];
  unreadCount: number;
}

export interface TicketPresenceViewer {
  userId: string;
  fullName: string;
  role: string;
}

export interface TicketPresenceUpdatedPayload {
  ticketId: string;
  viewers: TicketPresenceViewer[];
}

export interface TicketTypingPayload {
  ticketId: string;
  userId: string;
  fullName: string;
  isTyping: boolean;
}

export interface TicketUpdatedRealtimePayload {
  ticketId: string;
  code: string;
  changeType: string;
  newStatus: string | null;
  assignedAgentId: string | null;
  occurredOnUtc: string;
}

export interface TicketCommentRealtimePayload {
  ticketId: string;
  commentId: string;
  authorId: string;
  isInternal: boolean;
  occurredOnUtc: string;
}
