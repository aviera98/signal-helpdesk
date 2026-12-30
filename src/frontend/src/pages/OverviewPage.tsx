import { KeyRound, ShieldCheck } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { useAuth } from '@/features/auth/AuthContext';
import { SystemStatusCard } from '@/features/system/SystemStatusCard';

export function OverviewPage() {
  const { user } = useAuth();
  const { t } = useTranslation();

  if (!user) {
    return null;
  }

  return (
    <div className="space-y-8">
      <section className="space-y-2">
        <div className="flex flex-wrap items-center gap-2">
          <Badge variant="outline">{user.organization.slug}</Badge>
          <Badge variant="secondary">{t(`roles.${user.role}`)}</Badge>
        </div>
        <h1 className="text-2xl font-bold tracking-tight sm:text-3xl">
          {t('overview.welcome', { name: user.fullName })}
        </h1>
        <p className="text-muted-foreground">
          {t('overview.subtitle', {
            organization: user.organization.name,
            slug: user.organization.slug,
            role: t(`roles.${user.role}`),
          })}
        </p>
      </section>

      <section className="grid gap-5 sm:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2 text-base">
              <ShieldCheck className="h-4 w-4 text-primary" aria-hidden="true" />
              <span>{t('overview.tenantCardTitle')}</span>
            </CardTitle>
          </CardHeader>
          <CardContent>
            <CardDescription className="leading-relaxed">
              {t('overview.tenantCardDesc')}
            </CardDescription>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2 text-base">
              <KeyRound className="h-4 w-4 text-primary" aria-hidden="true" />
              <span>{t('overview.rbacCardTitle')}</span>
            </CardTitle>
          </CardHeader>
          <CardContent>
            <CardDescription className="leading-relaxed">
              {t('overview.rbacCardDesc')}
            </CardDescription>
          </CardContent>
        </Card>
      </section>

      <section>
        <SystemStatusCard />
      </section>
    </div>
  );
}
