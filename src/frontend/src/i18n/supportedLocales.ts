export interface LocaleDefinition {
  readonly code: string;
  readonly nativeName: string;
  readonly shortLabel: string;
}

/**
 * Central registry of supported UI locales.
 * To add a new language in the future:
 * 1. Create `src/i18n/locales/<code>/common.json`
 * 2. Register it in `src/i18n/index.ts` and add an entry here.
 */
export const SUPPORTED_LOCALES = [
  { code: 'en', nativeName: 'English', shortLabel: 'EN' },
  { code: 'es', nativeName: 'Español', shortLabel: 'ES' },
  { code: 'pt', nativeName: 'Português', shortLabel: 'PT' },
  { code: 'zh-CN', nativeName: '简体中文', shortLabel: '中文' },
] as const satisfies readonly LocaleDefinition[];

export type SupportedLocaleCode = (typeof SUPPORTED_LOCALES)[number]['code'];

export const DEFAULT_LOCALE: SupportedLocaleCode = 'en';

export function normalizeLocaleCode(rawLocale?: string | null): SupportedLocaleCode {
  if (!rawLocale) {
    return DEFAULT_LOCALE;
  }

  const lower = rawLocale.trim().toLowerCase();
  if (lower.startsWith('zh')) return 'zh-CN';
  if (lower.startsWith('es')) return 'es';
  if (lower.startsWith('pt')) return 'pt';
  if (lower.startsWith('en')) return 'en';

  return DEFAULT_LOCALE;
}
