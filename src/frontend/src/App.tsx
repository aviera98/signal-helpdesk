import { Clock, Layers, Radio, ShieldCheck } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { LanguageSwitcher } from '@/components/layout/LanguageSwitcher';
import { ThemeToggle } from '@/components/layout/ThemeToggle';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { SystemStatusCard } from '@/features/system/SystemStatusCard';

export function App() {
  const { t } = useTranslation();

  const pillars = [
    {
      key: 'tenancy',
      icon: ShieldCheck,
      title: t('pillars.tenancy.title'),
      description: t('pillars.tenancy.description'),
    },
    {
      key: 'realtime',
      icon: Radio,
      title: t('pillars.realtime.title'),
      description: t('pillars.realtime.description'),
    },
    {
      key: 'sla',
      icon: Clock,
      title: t('pillars.sla.title'),
      description: t('pillars.sla.description'),
    },
    {
      key: 'observability',
      icon: Layers,
      title: t('pillars.observability.title'),
      description: t('pillars.observability.description'),
    },
  ] as const;

  return (
    <div className="min-h-screen bg-background text-foreground">
      <header className="border-b border-border bg-card/70 backdrop-blur-sm">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-3 px-6 py-4">
          <div className="flex items-center gap-3">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary text-primary-foreground font-bold">
              S
            </div>
            <span className="font-semibold tracking-tight">{t('brand.name')}</span>
            <Badge variant="secondary">{t('brand.badge')}</Badge>
          </div>

          <div className="flex items-center gap-2">
            <LanguageSwitcher />
            <ThemeToggle />
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-6xl space-y-10 px-6 py-12">
        <section className="max-w-3xl space-y-4">
          <Badge variant="outline">{t('hero.eyebrow')}</Badge>
          <h1 className="text-3xl font-bold tracking-tight sm:text-4xl">{t('hero.title')}</h1>
          <p className="text-base text-muted-foreground sm:text-lg">{t('hero.subtitle')}</p>
        </section>

        <section className="grid gap-5 sm:grid-cols-2">
          {pillars.map(({ key, icon: Icon, title, description }) => (
            <Card key={key}>
              <CardHeader>
                <CardTitle className="flex items-center gap-2.5 text-base">
                  <Icon className="h-4 w-4 text-primary" aria-hidden="true" />
                  <span>{title}</span>
                </CardTitle>
              </CardHeader>
              <CardContent>
                <CardDescription className="leading-relaxed">{description}</CardDescription>
              </CardContent>
            </Card>
          ))}
        </section>

        <section>
          <SystemStatusCard />
        </section>
      </main>
    </div>
  );
}

export default App;
