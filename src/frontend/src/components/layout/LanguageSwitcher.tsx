import { Languages } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { normalizeLocaleCode, SUPPORTED_LOCALES } from '@/i18n/supportedLocales';

export function LanguageSwitcher() {
  const { i18n, t } = useTranslation();
  const activeLocale = normalizeLocaleCode(i18n.resolvedLanguage ?? i18n.language);

  return (
    <div className="inline-flex items-center gap-1.5 rounded-md border border-border bg-card px-2.5 py-1 text-sm">
      <Languages className="h-4 w-4 text-muted-foreground" aria-hidden="true" />
      <select
        aria-label={t('controls.languageLabel')}
        value={activeLocale}
        onChange={(event) => {
          void i18n.changeLanguage(event.target.value);
        }}
        className="bg-transparent text-sm font-medium text-foreground focus:outline-none cursor-pointer"
      >
        {SUPPORTED_LOCALES.map((locale) => (
          <option key={locale.code} value={locale.code} className="bg-card text-foreground">
            {locale.nativeName}
          </option>
        ))}
      </select>
    </div>
  );
}
