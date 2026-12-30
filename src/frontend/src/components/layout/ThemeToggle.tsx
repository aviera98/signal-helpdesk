import { Moon, Sun } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Button } from '@/components/ui/button';
import { useTheme } from '@/providers/ThemeProvider';

export function ThemeToggle() {
  const { theme, toggleTheme } = useTheme();
  const { t } = useTranslation();

  return (
    <Button
      type="button"
      variant="outline"
      size="sm"
      onClick={toggleTheme}
      aria-label={t('controls.toggleTheme')}
    >
      {theme === 'dark' ? (
        <>
          <Sun className="h-4 w-4" aria-hidden="true" />
          <span>{t('controls.themeLight')}</span>
        </>
      ) : (
        <>
          <Moon className="h-4 w-4" aria-hidden="true" />
          <span>{t('controls.themeDark')}</span>
        </>
      )}
    </Button>
  );
}
