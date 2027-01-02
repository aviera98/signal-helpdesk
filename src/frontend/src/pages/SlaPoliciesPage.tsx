import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Clock, Save } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { ApiError } from '@/api/httpClient';
import { Alert } from '@/components/ui/alert';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { useAuth } from '@/features/auth/AuthContext';
import {
  getSlaPoliciesApi,
  type SlaPolicyDto,
  updateSlaPoliciesApi,
} from '@/features/sla/slaAndDashboardApi';
import { priorityBadgeVariant } from '@/pages/TicketsPage';
import { ORG_ADMIN_ROLES } from '@/types/auth';

/**
 * Organization SLA target configuration screen. Agents have read-only visibility;
 * only Owners and Admins can persist changes (`PUT /api/v1/sla-policies`).
 */
export function SlaPoliciesPage() {
  const { user } = useAuth();
  const { t } = useTranslation();
  const queryClient = useQueryClient();

  const canEdit = user ? ORG_ADMIN_ROLES.includes(user.role) : false;
  const [drafts, setDrafts] = useState<SlaPolicyDto[]>([]);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; message: string } | null>(
    null,
  );

  const policiesQuery = useQuery({
    queryKey: ['sla-policies', user?.organization.id],
    queryFn: getSlaPoliciesApi,
  });

  useEffect(() => {
    if (policiesQuery.data) {
      setDrafts(policiesQuery.data);
    }
  }, [policiesQuery.data]);

  const saveMutation = useMutation({
    mutationFn: () =>
      updateSlaPoliciesApi(
        drafts.map((d) => ({
          priority: d.priority,
          firstResponseTargetMinutes: d.firstResponseTargetMinutes,
          resolutionTargetMinutes: d.resolutionTargetMinutes,
          atRiskThresholdPercent: d.atRiskThresholdPercent,
        })),
      ),
    onSuccess: async () => {
      setFeedback({ type: 'success', message: t('sla.savedSuccess') });
      await queryClient.invalidateQueries({ queryKey: ['sla-policies'] });
    },
    onError: (err) => {
      // Prefer the first field-level FluentValidation code from ProblemDetails.errors
      // before falling back to the top-level errorCode so users see actionable localized messages.
      const code =
        err instanceof ApiError
          ? (err.problem?.errors?.[0]?.code ?? err.errorCode)
          : undefined;
      const message = code
        ? t(`errors.${code}`, { defaultValue: t('errors.generic') })
        : t('errors.generic');
      setFeedback({ type: 'error', message });
    },
  });

  function updateField(
    priority: SlaPolicyDto['priority'],
    field: 'firstResponseTargetMinutes' | 'resolutionTargetMinutes' | 'atRiskThresholdPercent',
    value: number,
  ) {
    setDrafts((prev) =>
      prev.map((item) => (item.priority === priority ? { ...item, [field]: value } : item)),
    );
  }

  return (
    <div className="space-y-6">
      <div className="space-y-1">
        <h1 className="flex items-center gap-2 text-2xl font-bold tracking-tight">
          <Clock className="h-5 w-5 text-primary" aria-hidden="true" />
          <span>{t('sla.title')}</span>
        </h1>
        <p className="text-sm text-muted-foreground">{t('sla.subtitle')}</p>
      </div>

      {!canEdit && <Alert>{t('sla.readOnlyNotice')}</Alert>}
      {feedback && (
        <Alert variant={feedback.type === 'success' ? 'success' : 'destructive'}>
          {feedback.message}
        </Alert>
      )}

      <Card>
        <CardHeader>
          <CardTitle className="text-base">{t('sla.cardTitle')}</CardTitle>
          <CardDescription>{t('sla.cardSubtitle')}</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          {policiesQuery.isLoading ? (
            <div className="text-sm text-muted-foreground">{t('sla.loading')}</div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-border text-xs uppercase text-muted-foreground">
                  <tr>
                    <th className="py-3 pr-4 font-medium">{t('tickets.colPriority')}</th>
                    <th className="py-3 px-4 font-medium">{t('sla.firstResponseCol')}</th>
                    <th className="py-3 px-4 font-medium">{t('sla.resolutionCol')}</th>
                    <th className="py-3 pl-4 font-medium">{t('sla.thresholdCol')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {drafts.map((policy) => (
                    <tr key={policy.priority}>
                      <td className="py-3 pr-4">
                        <Badge variant={priorityBadgeVariant(policy.priority)}>
                          {t(`tickets.priorities.${policy.priority}`)}
                        </Badge>
                      </td>
                      <td className="py-3 px-4">
                        <Input
                          type="number"
                          min={1}
                          disabled={!canEdit}
                          value={policy.firstResponseTargetMinutes}
                          onChange={(e) =>
                            updateField(
                              policy.priority,
                              'firstResponseTargetMinutes',
                              Number(e.target.value),
                            )
                          }
                          className="w-28"
                        />
                      </td>
                      <td className="py-3 px-4">
                        <Input
                          type="number"
                          min={1}
                          disabled={!canEdit}
                          value={policy.resolutionTargetMinutes}
                          onChange={(e) =>
                            updateField(
                              policy.priority,
                              'resolutionTargetMinutes',
                              Number(e.target.value),
                            )
                          }
                          className="w-28"
                        />
                      </td>
                      <td className="py-3 pl-4">
                        <Input
                          type="number"
                          min={50}
                          max={95}
                          disabled={!canEdit}
                          value={policy.atRiskThresholdPercent}
                          onChange={(e) =>
                            updateField(
                              policy.priority,
                              'atRiskThresholdPercent',
                              Number(e.target.value),
                            )
                          }
                          className="w-24"
                        />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {canEdit && drafts.length > 0 && (
            <div className="flex justify-end pt-2">
              <Button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => {
                  setFeedback(null);
                  saveMutation.mutate();
                }}
              >
                <Save className="h-4 w-4" aria-hidden="true" />
                <span>{saveMutation.isPending ? t('sla.saving') : t('sla.saveButton')}</span>
              </Button>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
