import {
  clearAuthSession,
  loadAuthSession,
  saveAuthSession,
} from '@/features/auth/authStorage';
import i18n from '@/i18n';
import { normalizeLocaleCode } from '@/i18n/supportedLocales';
import type { ApiProblemDetails, AuthResponse } from '@/types/auth';

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? '';

export class ApiError extends Error {
  public readonly status: number;
  public readonly errorCode?: string;
  public readonly problem?: ApiProblemDetails;

  constructor(status: number, message: string, problem?: ApiProblemDetails) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.errorCode = problem?.errorCode;
    this.problem = problem;
  }
}

// Single-flight promise deduplicates concurrent 401 refresh calls so rotating refresh tokens
// are never submitted twice in parallel (which would trigger backend reuse detection).
let activeRefreshPromise: Promise<string | null> | null = null;
let onSessionInvalidated: (() => void) | null = null;

export function registerSessionInvalidatedHandler(handler: (() => void) | null): void {
  onSessionInvalidated = handler;
}

async function parseProblemDetails(response: Response): Promise<ApiProblemDetails | undefined> {
  try {
    const contentType = response.headers.get('content-type') ?? '';
    if (contentType.includes('json')) {
      return (await response.json()) as ApiProblemDetails;
    }
  } catch {
    // Ignore JSON parse issues for empty or non-JSON bodies
  }
  return undefined;
}

async function tryRefreshAccessToken(): Promise<string | null> {
  if (activeRefreshPromise) {
    return activeRefreshPromise;
  }

  activeRefreshPromise = (async () => {
    const session = loadAuthSession();
    if (!session?.refreshToken) {
      return null;
    }

    try {
      const response = await fetch(`${API_BASE_URL}/api/v1/auth/refresh`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
          'Accept-Language': normalizeLocaleCode(i18n.resolvedLanguage ?? i18n.language),
        },
        body: JSON.stringify({ refreshToken: session.refreshToken }),
      });

      if (!response.ok) {
        clearAuthSession();
        onSessionInvalidated?.();
        return null;
      }

      const authData = (await response.json()) as AuthResponse;
      saveAuthSession(authData);
      return authData.accessToken;
    } catch {
      return null;
    } finally {
      activeRefreshPromise = null;
    }
  })();

  return activeRefreshPromise;
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  skipAuth?: boolean;
  headers?: HeadersInit;
}

/**
 * Core HTTP client wrapper that attaches the active JWT bearer token, synchronizes the UI's
 * `Accept-Language` header with ASP.NET Core localization, performs a single automatic refresh-and-retry
 * on `401 Unauthorized`, and parses RFC 9457 ProblemDetails into typed `ApiError` instances.
 */
export async function apiRequest<TResponse>(
  path: string,
  options: RequestOptions = {},
  isRetry = false,
): Promise<TResponse> {
  const activeLocale = normalizeLocaleCode(i18n.resolvedLanguage ?? i18n.language);
  const session = options.skipAuth ? null : loadAuthSession();

  const headers = new Headers(options.headers);
  headers.set('Accept', 'application/json');
  headers.set('Accept-Language', activeLocale);

  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
  }

  if (session?.accessToken) {
    headers.set('Authorization', `Bearer ${session.accessToken}`);
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    method: options.method ?? 'GET',
    headers,
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
  });

  if (response.status === 401 && !options.skipAuth && !isRetry && session?.refreshToken) {
    const newToken = await tryRefreshAccessToken();
    if (newToken) {
      return apiRequest<TResponse>(path, options, true);
    }
  }

  if (!response.ok) {
    const problem = await parseProblemDetails(response);
    throw new ApiError(
      response.status,
      problem?.detail ?? problem?.title ?? `HTTP ${response.status}`,
      problem,
    );
  }

  if (response.status === 204) {
    return undefined as TResponse;
  }

  return (await response.json()) as TResponse;
}

export function apiGet<TResponse>(path: string, skipAuth = false): Promise<TResponse> {
  return apiRequest<TResponse>(path, { method: 'GET', skipAuth });
}

export function apiPost<TResponse>(
  path: string,
  body: unknown,
  skipAuth = false,
): Promise<TResponse> {
  return apiRequest<TResponse>(path, { method: 'POST', body, skipAuth });
}

export function apiPatch<TResponse>(path: string, body: unknown): Promise<TResponse> {
  return apiRequest<TResponse>(path, { method: 'PATCH', body });
}

export function apiPut<TResponse>(path: string, body: unknown): Promise<TResponse> {
  return apiRequest<TResponse>(path, { method: 'PUT', body });
}
