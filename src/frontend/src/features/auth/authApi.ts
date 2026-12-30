import { apiGet, apiPost } from '@/api/httpClient';
import type { AuthResponse, AuthenticatedUser } from '@/types/auth';

export interface RegisterOrganizationPayload {
  organizationName: string;
  organizationSlug?: string;
  fullName: string;
  email: string;
  password: string;
}

export interface LoginPayload {
  email: string;
  password: string;
}

export function registerOrganizationApi(payload: RegisterOrganizationPayload): Promise<AuthResponse> {
  return apiPost<AuthResponse>('/api/v1/auth/register-organization', payload, true);
}

export function loginApi(payload: LoginPayload): Promise<AuthResponse> {
  return apiPost<AuthResponse>('/api/v1/auth/login', payload, true);
}

export function demoLoginApi(role: 'Owner' | 'Agent' | 'Requester'): Promise<AuthResponse> {
  return apiPost<AuthResponse>('/api/v1/auth/demo-login', { role }, true);
}

export function logoutApi(refreshToken: string): Promise<void> {
  return apiPost<void>('/api/v1/auth/logout', { refreshToken }, true);
}

export function getCurrentUserApi(): Promise<AuthenticatedUser> {
  return apiGet<AuthenticatedUser>('/api/v1/auth/me');
}
