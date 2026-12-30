import { apiGet, apiPatch, apiPost } from '@/api/httpClient';
import type { NotificationsListResponse } from '@/types/realtime';

export function getNotificationsApi(limit = 30): Promise<NotificationsListResponse> {
  return apiGet<NotificationsListResponse>(`/api/v1/notifications?limit=${limit}`);
}

export function markNotificationReadApi(notificationId: string): Promise<void> {
  return apiPatch<void>(`/api/v1/notifications/${notificationId}/read`, {});
}

export function markAllNotificationsReadApi(): Promise<void> {
  return apiPost<void>('/api/v1/notifications/read-all', {});
}
