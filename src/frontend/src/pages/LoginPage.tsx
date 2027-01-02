import { zodResolver } from '@hookform/resolvers/zod';
import { Sparkles } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { ApiError } from '@/api/httpClient';
import { Alert } from '@/components/ui/alert';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { useAuth } from '@/features/auth/AuthContext';
import { AuthLayout } from '@/layouts/AuthLayout';

const loginSchema = z.object({
  email: z.string().email('errors.validation.emailInvalid'),
  password: z.string().min(1, 'errors.validation.passwordPolicy'),
});

type LoginFormValues = z.infer<typeof loginSchema>;

/**
 * Sign-in screen supporting standard email/password authentication alongside the
 * 1-Click Interactive Sandbox (Owner, Agent, Requester) for zero-friction demo exploration.
 */
export function LoginPage() {
  const { t } = useTranslation();
  const { login, demoLogin } = useAuth();
  const navigate = useNavigate();
  const [serverError, setServerError] = useState<string | null>(null);
  const [demoLoadingRole, setDemoLoadingRole] = useState<'Owner' | 'Agent' | 'Requester' | null>(
    null,
  );

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
  });

  async function onSubmit(values: LoginFormValues) {
    setServerError(null);
    try {
      await login(values);
      navigate('/', { replace: true });
    } catch (err) {
      if (err instanceof ApiError && err.errorCode) {
        setServerError(t(`errors.${err.errorCode}`, { defaultValue: t('errors.generic') }));
      } else {
        setServerError(t('errors.generic'));
      }
    }
  }

  async function onDemoLogin(role: 'Owner' | 'Agent' | 'Requester') {
    setServerError(null);
    setDemoLoadingRole(role);
    try {
      await demoLogin(role);
      navigate('/', { replace: true });
    } catch (err) {
      if (err instanceof ApiError && err.errorCode) {
        setServerError(t(`errors.${err.errorCode}`, { defaultValue: t('errors.generic') }));
      } else {
        setServerError(t('errors.generic'));
      }
    } finally {
      setDemoLoadingRole(null);
    }
  }

  return (
    <AuthLayout>
      <div className="w-full max-w-md space-y-4">
        <Card>
          <CardHeader>
            <CardTitle className="text-xl">{t('auth.loginTitle')}</CardTitle>
            <CardDescription>{t('auth.loginSubtitle')}</CardDescription>
          </CardHeader>
          <CardContent>
            <form
              className="space-y-4"
              onSubmit={(e) => {
                void handleSubmit(onSubmit)(e);
              }}
              noValidate
            >
              {serverError && <Alert variant="destructive">{serverError}</Alert>}

              <div className="space-y-1.5">
                <Label htmlFor="login-email">{t('auth.email')}</Label>
                <Input
                  id="login-email"
                  type="email"
                  autoComplete="email"
                  placeholder={t('auth.emailPlaceholder')}
                  {...register('email')}
                />
                {errors.email?.message && (
                  <p className="text-xs text-destructive">{t(errors.email.message)}</p>
                )}
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="login-password">{t('auth.password')}</Label>
                <Input
                  id="login-password"
                  type="password"
                  autoComplete="current-password"
                  {...register('password')}
                />
                {errors.password?.message && (
                  <p className="text-xs text-destructive">{t(errors.password.message)}</p>
                )}
              </div>

              <Button type="submit" className="w-full" disabled={isSubmitting || demoLoadingRole !== null}>
                {isSubmitting ? t('auth.signingIn') : t('auth.signInButton')}
              </Button>

              <p className="pt-2 text-center text-sm text-muted-foreground">
                {t('auth.noAccountPrompt')}{' '}
                <Link to="/register" className="font-medium text-primary hover:underline">
                  {t('auth.createWorkspaceLink')}
                </Link>
              </p>
            </form>
          </CardContent>
        </Card>

        <Card className="border-primary/30 bg-primary/5">
          <CardHeader className="pb-3">
            <CardTitle className="flex items-center gap-2 text-sm">
              <Sparkles className="h-4 w-4 text-primary" aria-hidden="true" />
              <span>{t('demo.title')}</span>
            </CardTitle>
            <CardDescription className="text-xs">{t('demo.subtitle')}</CardDescription>
          </CardHeader>
          <CardContent className="space-y-3">
            <div className="grid grid-cols-3 gap-2">
              {(['Owner', 'Agent', 'Requester'] as const).map((role) => (
                <Button
                  key={role}
                  type="button"
                  size="sm"
                  variant="outline"
                  data-testid={`demo-login-${role.toLowerCase()}`}
                  disabled={demoLoadingRole !== null || isSubmitting}
                  onClick={() => {
                    void onDemoLogin(role);
                  }}
                >
                  {demoLoadingRole === role ? '...' : t(`roles.${role}`)}
                </Button>
              ))}
            </div>
            <p className="text-[11px] text-muted-foreground">{t('demo.tip')}</p>
          </CardContent>
        </Card>
      </div>
    </AuthLayout>
  );
}
