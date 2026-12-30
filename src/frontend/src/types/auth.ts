export type SystemRole = 'Owner' | 'Admin' | 'Agent' | 'Requester';

export const STAFF_ROLES: readonly SystemRole[] = ['Owner', 'Admin', 'Agent'];
export const ORG_ADMIN_ROLES: readonly SystemRole[] = ['Owner', 'Admin'];

export interface OrganizationSummary {
  id: string;
  name: string;
  slug: string;
}

export interface AuthenticatedUser {
  id: string;
  email: string;
  fullName: string;
  role: SystemRole;
  organization: OrganizationSummary;
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  user: AuthenticatedUser;
}

export interface OrganizationMember {
  memberId: string;
  userId: string;
  email: string;
  fullName: string;
  role: SystemRole;
  isActive: boolean;
  joinedAtUtc: string;
}

export interface ApiProblemDetails {
  status?: number;
  title?: string;
  detail?: string;
  errorCode?: string;
  traceId?: string;
  errors?: Array<{ code: string; description: string }>;
}
