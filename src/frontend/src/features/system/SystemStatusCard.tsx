import { useQuery } from '@tanstack/react-query';
import { Activity, RefreshCw } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { apiGet } from '@/api/httpClient';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { normalizeLocaleCode } from '@/i18n/supportedLocales';

export interface SystemStatusDto {
  service: string;
  version: string;
  environment: string;
  architecturePattern: string;
  activeLocale: string;
  supportedLocales: string[];
  timestampUtc: string;
}

export function SystemStatusCard() {
  const { t, i18n } = useTranslation();
  const activeLocale = normalizeLocaleCode(i18n.resolvedLanguage ?? i18n.language);

  const statusQuery = useQuery({
    queryKey: ['system-status', activeLocale],
    queryFn: () => apiGet<SystemStatusDto>('/api/v1/system/status'),
    retry: false,
  });

  return (
    <Card>
      <CardHeader className="flex flex-row items-start justify-between gap-4">
        <div className="space-y-1">
          <CardTitle className="flex items-center gap-2 text-base">
            <Activity className="h-4 w-4 text-primary" aria-hidden="true" />
            <span>{t('statusCard.title')}</span>
          </CardTitle>
          <CardDescription>{t('statusCard.description')}</CardDescription>
        </div>

        {statusQuery.isLoading ? (
          <Badge variant="secondary">{t('statusCard.checking')}</Badge>
        ) : statusQuery.isSuccess ? (
          <Badge variant="success">{t('statusCard.connected')}</Badge>
        ) : (
          <Badge variant="warning">{t('statusCard.offline')}</Badge>
        )}
      </CardHeader>

      <CardContent className="flex flex-wrap items-center justify-between gap-4 text-sm">
        {statusQuery.data ? (
          <div className="grid gap-2 sm:grid-cols-2 w-full">
            <div className="rounded-lg bg-muted/60 p-3">
              <div className="text-xs text-muted-foreground">{t('statusCard.activeLocale')}</div>
              <div className="font-mono font-semibold">{statusQuery.data.activeLocale}</div>
            </div>
            <div className="rounded-lg bg-muted/60 p-3">
              <div className="text-xs text-muted-foreground">{t('statusCard.pattern')}</div>
              <div className="font-medium">{statusQuery.data.architecturePattern}</div>
            </div>
          </div>
        ) : (
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => {
              void statusQuery.refetch();
            }}
          >
            <RefreshCw className="h-3.5 w-3.5" aria-hidden="true" />
            <span>{t('statusCard.retry')}</span>
          </Button>
        )}
      </CardContent>
    </Card>
  );
}
