import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { UserPlus } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { z } from 'zod';
import { ApiError } from '@/api/httpClient';
import { Alert } from '@/components/ui/alert';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { useAuth } from '@/features/auth/AuthContext';
import {
  createOrganizationMemberApi,
  getOrganizationMembersApi,
  updateOrganizationMemberRoleApi,
} from '@/features/team/teamApi';
import { ORG_ADMIN_ROLES, type SystemRole } from '@/types/auth';

const createMemberSchema = z.object({
  fullName: z.string().trim().min(2, 'errors.validation.fullNameMin'),
  email: z.string().email('errors.validation.emailInvalid'),
  password: z
    .string()
    .min(8, 'errors.validation.passwordPolicy')
    .regex(/[A-Z]/, 'errors.validation.passwordPolicy')
    .regex(/[a-z]/, 'errors.validation.passwordPolicy')
    .regex(/[0-9]/, 'errors.validation.passwordPolicy'),
  role: z.enum(['Admin', 'Agent', 'Requester']),
});

type CreateMemberFormValues = z.infer<typeof createMemberSchema>;

const ASSIGNABLE_ROLES: Array<Exclude<SystemRole, 'Owner'>> = ['Admin', 'Agent', 'Requester'];

/**
 * Organization team directory and RBAC role management page.
 * Staff can view all tenant members; Owners and Admins can provision new accounts and update roles.
 */
export function TeamMembersPage() {
  const { user } = useAuth();
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; message: string } | null>(
    null,
  );

  const canManageTeam = user ? ORG_ADMIN_ROLES.includes(user.role) : false;

  const membersQuery = useQuery({
    queryKey: ['organization-members', user?.organization.id],
    queryFn: getOrganizationMembersApi,
  });

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateMemberFormValues>({
    resolver: zodResolver(createMemberSchema),
    defaultValues: {
      role: 'Agent',
    },
  });

  const createMutation = useMutation({
    mutationFn: createOrganizationMemberApi,
    onSuccess: async () => {
      reset({ fullName: '', email: '', password: '', role: 'Agent' });
      setFeedback({ type: 'success', message: t('team.memberAdded') });
      await queryClient.invalidateQueries({ queryKey: ['organization-members'] });
    },
    onError: (err) => {
      const message =
        err instanceof ApiError && err.errorCode
          ? t(`errors.${err.errorCode}`, { defaultValue: t('errors.generic') })
          : t('errors.generic');
      setFeedback({ type: 'error', message });
    },
  });

  const updateRoleMutation = useMutation({
    mutationFn: ({
      memberId,
      role,
    }: {
      memberId: string;
      role: Exclude<SystemRole, 'Owner'>;
    }) => updateOrganizationMemberRoleApi(memberId, role),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['organization-members'] });
    },
    onError: (err) => {
      const message =
        err instanceof ApiError && err.errorCode
          ? t(`errors.${err.errorCode}`, { defaultValue: t('errors.generic') })
          : t('errors.generic');
      setFeedback({ type: 'error', message });
    },
  });

  return (
    <div className="space-y-8">
      <section className="space-y-1">
        <h1 className="text-2xl font-bold tracking-tight">{t('team.title')}</h1>
        <p className="text-sm text-muted-foreground">
          {t('team.subtitle', { organization: user?.organization.name ?? '' })}
        </p>
      </section>

      {!canManageTeam && <Alert>{t('team.readOnlyNotice')}</Alert>}

      {canManageTeam && (
        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2 text-base">
              <UserPlus className="h-4 w-4 text-primary" aria-hidden="true" />
              <span>{t('team.addMemberTitle')}</span>
            </CardTitle>
            <CardDescription>{t('team.addMemberSubtitle')}</CardDescription>
          </CardHeader>
          <CardContent>
            <form
              className="space-y-4"
              onSubmit={(e) => {
                setFeedback(null);
                void handleSubmit((values) => createMutation.mutate(values))(e);
              }}
              noValidate
            >
              {feedback && (
                <Alert variant={feedback.type === 'success' ? 'success' : 'destructive'}>
                  {feedback.message}
                </Alert>
              )}

              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                <div className="space-y-1.5">
                  <Label htmlFor="member-name">{t('auth.fullName')}</Label>
                  <Input id="member-name" {...register('fullName')} />
                  {errors.fullName?.message && (
                    <p className="text-xs text-destructive">{t(errors.fullName.message)}</p>
                  )}
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="member-email">{t('auth.email')}</Label>
                  <Input id="member-email" type="email" {...register('email')} />
                  {errors.email?.message && (
                    <p className="text-xs text-destructive">{t(errors.email.message)}</p>
                  )}
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="member-password">{t('auth.password')}</Label>
                  <Input id="member-password" type="password" {...register('password')} />
                  {errors.password?.message && (
                    <p className="text-xs text-destructive">{t(errors.password.message)}</p>
                  )}
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="member-role">{t('team.roleLabel')}</Label>
                  <select
                    id="member-role"
                    {...register('role')}
                    className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  >
                    {ASSIGNABLE_ROLES.map((role) => (
                      <option key={role} value={role}>
                        {t(`roles.${role}`)}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <Button type="submit" disabled={createMutation.isPending}>
                {createMutation.isPending ? t('team.adding') : t('team.addButton')}
              </Button>
            </form>
          </CardContent>
        </Card>
      )}

      <Card>
        <CardContent className="p-0">
          {membersQuery.isLoading ? (
            <div className="p-6 text-sm text-muted-foreground">{t('team.loading')}</div>
          ) : !membersQuery.data?.length ? (
            <div className="p-6 text-sm text-muted-foreground">{t('team.empty')}</div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-border bg-muted/40 text-xs uppercase text-muted-foreground">
                  <tr>
                    <th className="px-6 py-3 font-medium">{t('team.tableName')}</th>
                    <th className="px-6 py-3 font-medium">{t('team.tableEmail')}</th>
                    <th className="px-6 py-3 font-medium">{t('team.tableRole')}</th>
                    <th className="px-6 py-3 font-medium">{t('team.tableStatus')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {membersQuery.data.map((member) => {
                    const isEditable =
                      canManageTeam && member.role !== 'Owner' && member.userId !== user?.id;

                    return (
                      <tr key={member.memberId} className="hover:bg-muted/20">
                        <td className="px-6 py-3.5 font-medium">{member.fullName}</td>
                        <td className="px-6 py-3.5 text-muted-foreground">{member.email}</td>
                        <td className="px-6 py-3.5">
                          {isEditable ? (
                            <select
                              aria-label={`${t('team.roleLabel')} ${member.fullName}`}
                              value={member.role}
                              disabled={updateRoleMutation.isPending}
                              onChange={(event) => {
                                updateRoleMutation.mutate({
                                  memberId: member.memberId,
                                  role: event.target.value as Exclude<SystemRole, 'Owner'>,
                                });
                              }}
                              className="rounded-md border border-input bg-background px-2.5 py-1 text-xs font-medium focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                            >
                              {ASSIGNABLE_ROLES.map((role) => (
                                <option key={role} value={role}>
                                  {t(`roles.${role}`)}
                                </option>
                              ))}
                            </select>
                          ) : (
                            <Badge variant={member.role === 'Owner' ? 'default' : 'secondary'}>
                              {t(`roles.${member.role}`)}
                            </Badge>
                          )}
                        </td>
                        <td className="px-6 py-3.5">
                          <Badge variant={member.isActive ? 'success' : 'outline'}>
                            {member.isActive ? t('team.statusActive') : t('team.statusInactive')}
                          </Badge>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
