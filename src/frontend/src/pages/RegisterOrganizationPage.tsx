import { zodResolver } from '@hookform/resolvers/zod';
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

const registerOrgSchema = z.object({
  organizationName: z.string().trim().min(2, 'errors.validation.orgNameMin'),
  organizationSlug: z.string().trim().optional(),
  fullName: z.string().trim().min(2, 'errors.validation.fullNameMin'),
  email: z.string().email('errors.validation.emailInvalid'),
  password: z
    .string()
    .min(8, 'errors.validation.passwordPolicy')
    .regex(/[A-Z]/, 'errors.validation.passwordPolicy')
    .regex(/[a-z]/, 'errors.validation.passwordPolicy')
    .regex(/[0-9]/, 'errors.validation.passwordPolicy'),
});

type RegisterOrgFormValues = z.infer<typeof registerOrgSchema>;

export function RegisterOrganizationPage() {
  const { t } = useTranslation();
  const { registerOrganization } = useAuth();
  const navigate = useNavigate();
  const [serverError, setServerError] = useState<string | null>(null);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<RegisterOrgFormValues>({
    resolver: zodResolver(registerOrgSchema),
  });

  async function onSubmit(values: RegisterOrgFormValues) {
    setServerError(null);
    try {
      await registerOrganization({
        organizationName: values.organizationName,
        organizationSlug: values.organizationSlug || undefined,
        fullName: values.fullName,
        email: values.email,
        password: values.password,
      });
      navigate('/', { replace: true });
    } catch (err) {
      if (err instanceof ApiError && err.errorCode) {
        setServerError(t(`errors.${err.errorCode}`, { defaultValue: t('errors.generic') }));
      } else {
        setServerError(t('errors.generic'));
      }
    }
  }

  return (
    <AuthLayout>
      <Card className="w-full max-w-lg">
        <CardHeader>
          <CardTitle className="text-xl">{t('auth.registerTitle')}</CardTitle>
          <CardDescription>{t('auth.registerSubtitle')}</CardDescription>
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

            <div className="grid gap-4 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="reg-org-name">{t('auth.organizationName')}</Label>
                <Input
                  id="reg-org-name"
                  placeholder={t('auth.organizationNamePlaceholder')}
                  {...register('organizationName')}
                />
                {errors.organizationName?.message && (
                  <p className="text-xs text-destructive">{t(errors.organizationName.message)}</p>
                )}
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="reg-org-slug">{t('auth.organizationSlug')}</Label>
                <Input
                  id="reg-org-slug"
                  placeholder={t('auth.organizationSlugPlaceholder')}
                  {...register('organizationSlug')}
                />
              </div>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="reg-full-name">{t('auth.fullName')}</Label>
              <Input
                id="reg-full-name"
                autoComplete="name"
                placeholder={t('auth.fullNamePlaceholder')}
                {...register('fullName')}
              />
              {errors.fullName?.message && (
                <p className="text-xs text-destructive">{t(errors.fullName.message)}</p>
              )}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="reg-email">{t('auth.email')}</Label>
              <Input
                id="reg-email"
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
              <Label htmlFor="reg-password">{t('auth.password')}</Label>
              <Input
                id="reg-password"
                type="password"
                autoComplete="new-password"
                {...register('password')}
              />
              <p className="text-xs text-muted-foreground">{t('auth.passwordHint')}</p>
              {errors.password?.message && (
                <p className="text-xs text-destructive">{t(errors.password.message)}</p>
              )}
            </div>

            <Button type="submit" className="w-full" disabled={isSubmitting}>
              {isSubmitting ? t('auth.creatingWorkspace') : t('auth.createWorkspaceButton')}
            </Button>

            <p className="pt-2 text-center text-sm text-muted-foreground">
              {t('auth.hasAccountPrompt')}{' '}
              <Link to="/login" className="font-medium text-primary hover:underline">
                {t('auth.signInLink')}
              </Link>
            </p>
          </form>
        </CardContent>
      </Card>
    </AuthLayout>
  );
}
