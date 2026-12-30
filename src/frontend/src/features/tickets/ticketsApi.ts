import { apiGet, apiPatch, apiPost } from '@/api/httpClient';
import type {
  CategoryDto,
  PagedTicketsResponse,
  TicketActivity,
  TicketComment,
  TicketDetail,
  TicketPriority,
  TicketStatus,
} from '@/types/ticket';

export interface GetTicketsParams {
  status?: TicketStatus | '';
  priority?: TicketPriority | '';
  categoryId?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}

export interface CreateTicketPayload {
  title: string;
  description: string;
  priority: TicketPriority;
  categoryId?: string | null;
}

export function getCategoriesApi(): Promise<CategoryDto[]> {
  return apiGet<CategoryDto[]>('/api/v1/categories');
}

export function getTicketsApi(params: GetTicketsParams): Promise<PagedTicketsResponse> {
  const qs = new URLSearchParams();
  if (params.status) qs.set('status', params.status);
  if (params.priority) qs.set('priority', params.priority);
  if (params.categoryId) qs.set('categoryId', params.categoryId);
  if (params.search?.trim()) qs.set('search', params.search.trim());
  qs.set('page', String(params.page ?? 1));
  qs.set('pageSize', String(params.pageSize ?? 15));

  return apiGet<PagedTicketsResponse>(`/api/v1/tickets?${qs.toString()}`);
}

export function createTicketApi(payload: CreateTicketPayload): Promise<TicketDetail> {
  return apiPost<TicketDetail>('/api/v1/tickets', payload);
}

export function getTicketByIdApi(ticketId: string): Promise<TicketDetail> {
  return apiGet<TicketDetail>(`/api/v1/tickets/${ticketId}`);
}

export function changeTicketStatusApi(
  ticketId: string,
  status: TicketStatus,
): Promise<TicketDetail> {
  return apiPatch<TicketDetail>(`/api/v1/tickets/${ticketId}/status`, { status });
}

export function assignTicketApi(
  ticketId: string,
  assignedAgentId: string | null,
): Promise<TicketDetail> {
  return apiPatch<TicketDetail>(`/api/v1/tickets/${ticketId}/assign`, { assignedAgentId });
}

export function changeTicketPriorityApi(
  ticketId: string,
  priority: TicketPriority,
): Promise<TicketDetail> {
  return apiPatch<TicketDetail>(`/api/v1/tickets/${ticketId}/priority`, { priority });
}

export function getTicketCommentsApi(ticketId: string): Promise<TicketComment[]> {
  return apiGet<TicketComment[]>(`/api/v1/tickets/${ticketId}/comments`);
}

export function addTicketCommentApi(
  ticketId: string,
  payload: { body: string; isInternal: boolean },
): Promise<TicketComment> {
  return apiPost<TicketComment>(`/api/v1/tickets/${ticketId}/comments`, payload);
}

export function getTicketActivitiesApi(ticketId: string): Promise<TicketActivity[]> {
  return apiGet<TicketActivity[]>(`/api/v1/tickets/${ticketId}/activities`);
}
