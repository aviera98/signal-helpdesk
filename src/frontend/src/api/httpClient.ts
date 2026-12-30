import i18n from '@/i18n';
import { normalizeLocaleCode } from '@/i18n/supportedLocales';

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? '';

export async function apiGet<TResponse>(path: string, init?: RequestInit): Promise<TResponse> {
  const activeLocale = normalizeLocaleCode(i18n.resolvedLanguage ?? i18n.language);

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    method: 'GET',
    headers: {
      Accept: 'application/json',
      'Accept-Language': activeLocale,
      ...init?.headers,
    },
  });

  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }

  return (await response.json()) as TResponse;
}
