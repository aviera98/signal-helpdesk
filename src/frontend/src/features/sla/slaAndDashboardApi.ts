import { apiGet, apiPut } from '@/api/httpClient';
import type { TicketPriority } from '@/types/ticket';

export interface SlaPolicyDto {
  id: string;
  priority: TicketPriority;
  firstResponseTargetMinutes: number;
  resolutionTargetMinutes: number;
  atRiskThresholdPercent: number;
  updatedAtUtc: string;
}

export interface DashboardSummaryDto {
  totalTickets: number;
  openCount: number;
  inProgressCount: number;
  waitingOnCustomerCount: number;
  resolvedCount: number;
  closedCount: number;
  slaOnTrackCount: number;
  slaAtRiskCount: number;
  slaBreachedCount: number;
  slaMetCount: number;
  slaCompliancePercent: number;
  averageResolutionMinutes: number;
  byPriority: Array<{ priority: TicketPriority; count: number }>;
  agentWorkload: Array<{ agentId: string; agentName: string; activeTickets: number }>;
  computedAtUtc: string;
  servedFromCache: boolean;
}

export function getSlaPoliciesApi(): Promise<SlaPolicyDto[]> {
  return apiGet<SlaPolicyDto[]>('/api/v1/sla-policies');
}

export function updateSlaPoliciesApi(
  policies: Array<{
    priority: TicketPriority;
    firstResponseTargetMinutes: number;
    resolutionTargetMinutes: number;
    atRiskThresholdPercent: number;
  }>,
): Promise<SlaPolicyDto[]> {
  return apiPut<SlaPolicyDto[]>('/api/v1/sla-policies', { policies });
}

export function getDashboardSummaryApi(): Promise<DashboardSummaryDto> {
  return apiGet<DashboardSummaryDto>('/api/v1/dashboard/summary');
}
