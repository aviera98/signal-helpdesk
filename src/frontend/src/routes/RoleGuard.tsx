import { ShieldAlert } from 'lucide-react';
import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { useAuth } from '@/features/auth/AuthContext';
import type { SystemRole } from '@/types/auth';

interface RoleGuardProps {
  allowedRoles: readonly SystemRole[];
  children: ReactNode;
}

export function RoleGuard({ allowedRoles, children }: RoleGuardProps) {
  const { user } = useAuth();
  const { t } = useTranslation();

  if (!user || !allowedRoles.includes(user.role)) {
    return (
      <Card className="max-w-xl">
        <CardHeader>
          <CardTitle className="flex items-center gap-2 text-destructive">
            <ShieldAlert className="h-5 w-5" aria-hidden="true" />
            <span>{t('team.accessDeniedTitle')}</span>
          </CardTitle>
          <CardDescription>{t('team.accessDeniedBody')}</CardDescription>
        </CardHeader>
        <CardContent />
      </Card>
    );
  }

  return <>{children}</>;
}
