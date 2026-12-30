export type TicketStatus = 'Open' | 'InProgress' | 'WaitingOnCustomer' | 'Resolved' | 'Closed';
export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type SlaStatus = 'OnTrack' | 'AtRisk' | 'Breached' | 'Met';

export const TICKET_STATUSES: readonly TicketStatus[] = [
  'Open',
  'InProgress',
  'WaitingOnCustomer',
  'Resolved',
  'Closed',
];

export const TICKET_PRIORITIES: readonly TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];

export interface CategoryDto {
  id: string;
  name: string;
  colorHex: string;
  createdAtUtc: string;
}

export interface TicketUserRef {
  id: string;
  fullName: string;
  email: string;
}

export interface TicketCategoryRef {
  id: string;
  name: string;
  colorHex: string;
}

export interface TicketListItem {
  id: string;
  code: string;
  title: string;
  status: TicketStatus;
  priority: TicketPriority;
  slaStatus: SlaStatus;
  resolutionDueAtUtc: string | null;
  category: TicketCategoryRef | null;
  requester: TicketUserRef;
  assignedAgent: TicketUserRef | null;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface TicketDetail extends TicketListItem {
  description: string;
  firstResponseDueAtUtc: string | null;
  firstRespondedAtUtc: string | null;
  resolvedAtUtc: string | null;
  closedAtUtc: string | null;
}

export interface PagedTicketsResponse {
  items: TicketListItem[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface TicketComment {
  id: string;
  ticketId: string;
  author: TicketUserRef;
  body: string;
  isInternal: boolean;
  createdAtUtc: string;
}

export interface TicketActivity {
  id: string;
  ticketId: string;
  actor: TicketUserRef | null;
  activityType: string;
  metadataJson: string;
  createdAtUtc: string;
}
