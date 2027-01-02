import { useQuery } from '@tanstack/react-query';
import {
  AlertTriangle,
  BarChart3,
  CheckCircle2,
  Clock,
  Database,
  Inbox,
  KeyRound,
  ShieldCheck,
} from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { useAuth } from '@/features/auth/AuthContext';
import { getDashboardSummaryApi } from '@/features/sla/slaAndDashboardApi';
import { SystemStatusCard } from '@/features/system/SystemStatusCard';
import { STAFF_ROLES } from '@/types/auth';

/**
 * Operational landing page: staff see live KPIs, priority breakdown, active agent workload,
 * and Redis cache status; requesters see tenant/RBAC overview cards.
 */
export function OverviewPage() {
  const { user } = useAuth();
  const { t } = useTranslation();

  const isStaff = user ? STAFF_ROLES.includes(user.role) : false;

  // Always refetch on mount (in addition to SignalR `DashboardInvalidated` invalidations)
  // so navigating back from Tickets immediately reflects fresh priority/backlog metrics.
  const dashboardQuery = useQuery({
    queryKey: ['dashboard-summary', user?.organization.id],
    queryFn: getDashboardSummaryApi,
    enabled: isStaff,
    refetchOnMount: 'always',
  });

  if (!user) {
    return null;
  }

  const summary = dashboardQuery.data;
  const activeBacklog = summary
    ? summary.openCount + summary.inProgressCount + summary.waitingOnCustomerCount
    : 0;
  const maxPriorityCount = Math.max(1, ...(summary?.byPriority.map((p) => p.count) ?? [1]));

  return (
    <div className="space-y-8">
      <section className="flex flex-wrap items-start justify-between gap-4">
        <div className="space-y-2">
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
        </div>

        {isStaff && summary && (
          <Badge variant={summary.servedFromCache ? 'success' : 'outline'} className="gap-1.5">
            <Database className="h-3.5 w-3.5" aria-hidden="true" />
            <span>
              {summary.servedFromCache ? t('dashboard.cacheHit') : t('dashboard.cacheFresh')}
            </span>
          </Badge>
        )}
      </section>

      {isStaff && summary ? (
        <>
          <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <Card>
              <CardHeader className="pb-2">
                <CardDescription className="flex items-center justify-between">
                  <span>{t('dashboard.activeBacklog')}</span>
                  <Inbox className="h-4 w-4 text-primary" aria-hidden="true" />
                </CardDescription>
                <CardTitle className="text-3xl">{activeBacklog}</CardTitle>
              </CardHeader>
              <CardContent className="text-xs text-muted-foreground">
                {t('dashboard.totalTicketsCount', { count: summary.totalTickets })}
              </CardContent>
            </Card>

            <Card>
              <CardHeader className="pb-2">
                <CardDescription className="flex items-center justify-between">
                  <span>{t('dashboard.slaCompliance')}</span>
                  <CheckCircle2 className="h-4 w-4 text-emerald-500" aria-hidden="true" />
                </CardDescription>
                <CardTitle className="text-3xl">{summary.slaCompliancePercent}%</CardTitle>
              </CardHeader>
              <CardContent className="text-xs text-muted-foreground">
                {t('dashboard.slaMetCount', { count: summary.slaMetCount })}
              </CardContent>
            </Card>

            <Card>
              <CardHeader className="pb-2">
                <CardDescription className="flex items-center justify-between">
                  <span>{t('dashboard.slaAlerts')}</span>
                  <AlertTriangle className="h-4 w-4 text-amber-500" aria-hidden="true" />
                </CardDescription>
                <CardTitle className="text-3xl">
                  {summary.slaAtRiskCount + summary.slaBreachedCount}
                </CardTitle>
              </CardHeader>
              <CardContent className="text-xs text-muted-foreground">
                {t('dashboard.slaBreakdown', {
                  atRisk: summary.slaAtRiskCount,
                  breached: summary.slaBreachedCount,
                })}
              </CardContent>
            </Card>

            <Card>
              <CardHeader className="pb-2">
                <CardDescription className="flex items-center justify-between">
                  <span>{t('dashboard.mttr')}</span>
                  <Clock className="h-4 w-4 text-primary" aria-hidden="true" />
                </CardDescription>
                <CardTitle className="text-3xl">{summary.averageResolutionMinutes}m</CardTitle>
              </CardHeader>
              <CardContent className="text-xs text-muted-foreground">
                {t('dashboard.resolvedCount', { count: summary.resolvedCount + summary.closedCount })}
              </CardContent>
            </Card>
          </section>

          <section className="grid gap-5 lg:grid-cols-2">
            <Card>
              <CardHeader>
                <CardTitle className="flex items-center gap-2 text-base">
                  <BarChart3 className="h-4 w-4 text-primary" aria-hidden="true" />
                  <span>{t('dashboard.byPriorityTitle')}</span>
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-3">
                {summary.byPriority.map((item) => (
                  <div key={item.priority} className="space-y-1">
                    <div className="flex justify-between text-xs">
                      <span className="font-medium">{t(`tickets.priorities.${item.priority}`)}</span>
                      <span className="text-muted-foreground">{item.count}</span>
                    </div>
                    <div className="h-2 overflow-hidden rounded-full bg-muted">
                      <div
                        className="h-full rounded-full bg-primary transition-all"
                        style={{ width: `${Math.round((item.count / maxPriorityCount) * 100)}%` }}
                      />
                    </div>
                  </div>
                ))}
              </CardContent>
            </Card>

            <Card>
              <CardHeader>
                <CardTitle className="text-base">{t('dashboard.agentWorkloadTitle')}</CardTitle>
              </CardHeader>
              <CardContent>
                {summary.agentWorkload.length === 0 ? (
                  <p className="text-sm text-muted-foreground">{t('dashboard.noAssignedTickets')}</p>
                ) : (
                  <div className="space-y-3">
                    {summary.agentWorkload.map((agent) => (
                      <div key={agent.agentId} className="flex items-center justify-between text-sm">
                        <span className="font-medium">{agent.agentName}</span>
                        <Badge variant="secondary">{agent.activeTickets}</Badge>
                      </div>
                    ))}
                  </div>
                )}
              </CardContent>
            </Card>
          </section>
        </>
      ) : (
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
      )}

      <section>
        <SystemStatusCard />
      </section>
    </div>
  );
}
