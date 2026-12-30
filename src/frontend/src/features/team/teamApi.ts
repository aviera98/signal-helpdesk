import { apiGet, apiPatch, apiPost } from '@/api/httpClient';
import type { OrganizationMember, SystemRole } from '@/types/auth';

export interface CreateMemberPayload {
  fullName: string;
  email: string;
  password: string;
  role: Exclude<SystemRole, 'Owner'>;
}

export function getOrganizationMembersApi(): Promise<OrganizationMember[]> {
  return apiGet<OrganizationMember[]>('/api/v1/organization/members');
}

export function createOrganizationMemberApi(
  payload: CreateMemberPayload,
): Promise<OrganizationMember> {
  return apiPost<OrganizationMember>('/api/v1/organization/members', payload);
}

export function updateOrganizationMemberRoleApi(
  memberId: string,
  role: Exclude<SystemRole, 'Owner'>,
): Promise<OrganizationMember> {
  return apiPatch<OrganizationMember>(`/api/v1/organization/members/${memberId}/role`, { role });
}
