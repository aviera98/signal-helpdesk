import type { AuthResponse, AuthenticatedUser } from '@/types/auth';

/**
 * Auth sessions are intentionally persisted in `sessionStorage` (scoped per browser tab)
 * instead of `localStorage` so multiple roles (e.g., Agent + Requester) can be tested
 * simultaneously in adjacent tabs of the same browser without overwriting each other's JWT.
 */
const STORAGE_KEY = 'signal-helpdesk.auth-session';

export interface StoredAuthSession {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  user: AuthenticatedUser;
}

export function loadAuthSession(): StoredAuthSession | null {
  try {
    const raw = window.sessionStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }
    const parsed = JSON.parse(raw) as Partial<StoredAuthSession>;
    if (!parsed.accessToken || !parsed.refreshToken || !parsed.user) {
      return null;
    }
    return parsed as StoredAuthSession;
  } catch {
    return null;
  }
}

export function saveAuthSession(response: AuthResponse): StoredAuthSession {
  const session: StoredAuthSession = {
    accessToken: response.accessToken,
    accessTokenExpiresAtUtc: response.accessTokenExpiresAtUtc,
    refreshToken: response.refreshToken,
    user: response.user,
  };
  window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  return session;
}

export function clearAuthSession(): void {
  window.sessionStorage.removeItem(STORAGE_KEY);
}
