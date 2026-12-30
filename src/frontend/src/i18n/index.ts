import i18n from 'i18next';
import LanguageDetector from 'i18next-browser-languagedetector';
import { initReactI18next } from 'react-i18next';
import enCommon from './locales/en/common.json';
import esCommon from './locales/es/common.json';
import ptCommon from './locales/pt/common.json';
import zhCnCommon from './locales/zh-CN/common.json';
import { DEFAULT_LOCALE, normalizeLocaleCode, SUPPORTED_LOCALES } from './supportedLocales';

export const LOCALE_STORAGE_KEY = 'signal-helpdesk.locale';

export const resources = {
  en: { common: enCommon },
  es: { common: esCommon },
  pt: { common: ptCommon },
  'zh-CN': { common: zhCnCommon },
} as const;

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    defaultNS: 'common',
    fallbackLng: DEFAULT_LOCALE,
    supportedLngs: SUPPORTED_LOCALES.map((l) => l.code),
    nonExplicitSupportedLngs: false,
    load: 'currentOnly',
    detection: {
      order: ['localStorage', 'navigator'],
      lookupLocalStorage: LOCALE_STORAGE_KEY,
      caches: ['localStorage'],
      convertDetectedLanguage: (lng) => normalizeLocaleCode(lng),
    },
    interpolation: {
      escapeValue: false,
    },
  });

function syncDocumentLang(lng: string) {
  if (typeof document !== 'undefined') {
    document.documentElement.lang = normalizeLocaleCode(lng);
  }
}

syncDocumentLang(i18n.resolvedLanguage ?? i18n.language);
i18n.on('languageChanged', syncDocumentLang);

export default i18n;
