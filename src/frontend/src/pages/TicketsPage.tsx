/* eslint-disable react-refresh/only-export-components */
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Search, X } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';
import { z } from 'zod';
import { ApiError } from '@/api/httpClient';
import { Alert } from '@/components/ui/alert';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { createTicketApi, getCategoriesApi, getTicketsApi } from '@/features/tickets/ticketsApi';
import {
  type SlaStatus,
  TICKET_PRIORITIES,
  TICKET_STATUSES,
  type TicketPriority,
  type TicketStatus,
} from '@/types/ticket';

const createTicketSchema = z.object({
  title: z.string().trim().min(4, 'errors.validation.ticketTitleMin'),
  description: z.string().trim().min(8, 'errors.validation.ticketDescMin'),
  priority: z.enum(['Low', 'Medium', 'High', 'Critical']),
  categoryId: z.string().optional(),
});

type CreateTicketFormValues = z.infer<typeof createTicketSchema>;

export function statusBadgeVariant(status: TicketStatus) {
  switch (status) {
    case 'Open':
      return 'default' as const;
    case 'InProgress':
      return 'warning' as const;
    case 'WaitingOnCustomer':
      return 'secondary' as const;
    case 'Resolved':
      return 'success' as const;
    case 'Closed':
      return 'outline' as const;
  }
}

export function priorityBadgeVariant(priority: TicketPriority) {
  switch (priority) {
    case 'Critical':
      return 'destructive' as const;
    case 'High':
      return 'warning' as const;
    case 'Medium':
      return 'secondary' as const;
    case 'Low':
      return 'outline' as const;
  }
}

export function slaBadgeVariant(slaStatus: SlaStatus) {
  switch (slaStatus) {
    case 'Breached':
      return 'destructive' as const;
    case 'AtRisk':
      return 'warning' as const;
    case 'Met':
    case 'OnTrack':
      return 'success' as const;
  }
}

export function TicketsPage() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();

  const [statusFilter, setStatusFilter] = useState<TicketStatus | ''>('');
  const [priorityFilter, setPriorityFilter] = useState<TicketPriority | ''>('');
  const [categoryFilter, setCategoryFilter] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [showCreateForm, setShowCreateForm] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const categoriesQuery = useQuery({
    queryKey: ['categories'],
    queryFn: getCategoriesApi,
  });

  const ticketsQuery = useQuery({
    queryKey: ['tickets', statusFilter, priorityFilter, categoryFilter, search, page],
    queryFn: () =>
      getTicketsApi({
        status: statusFilter,
        priority: priorityFilter,
        categoryId: categoryFilter || undefined,
        search,
        page,
        pageSize: 15,
      }),
  });

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateTicketFormValues>({
    resolver: zodResolver(createTicketSchema),
    defaultValues: { priority: 'Medium', categoryId: '' },
  });

  const createMutation = useMutation({
    mutationFn: (values: CreateTicketFormValues) =>
      createTicketApi({
        title: values.title,
        description: values.description,
        priority: values.priority,
        categoryId: values.categoryId || null,
      }),
    onSuccess: async () => {
      reset({ title: '', description: '', priority: 'Medium', categoryId: '' });
      setShowCreateForm(false);
      setFormError(null);
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['tickets'] }),
        queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] }),
      ]);
    },
    onError: (err) => {
      setFormError(
        err instanceof ApiError && err.errorCode
          ? t(`errors.${err.errorCode}`, { defaultValue: t('errors.generic') })
          : t('errors.generic'),
      );
    },
  });

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight">{t('tickets.title')}</h1>
          <p className="text-sm text-muted-foreground">{t('tickets.subtitle')}</p>
        </div>

        <Button
          type="button"
          onClick={() => {
            setShowCreateForm((prev) => !prev);
            setFormError(null);
          }}
        >
          {showCreateForm ? (
            <>
              <X className="h-4 w-4" aria-hidden="true" />
              <span>{t('tickets.cancelNew')}</span>
            </>
          ) : (
            <>
              <Plus className="h-4 w-4" aria-hidden="true" />
              <span>{t('tickets.newTicket')}</span>
            </>
          )}
        </Button>
      </div>

      {showCreateForm && (
        <Card>
          <CardHeader>
            <CardTitle className="text-base">{t('tickets.createTitle')}</CardTitle>
            <CardDescription>{t('tickets.createSubtitle')}</CardDescription>
          </CardHeader>
          <CardContent>
            <form
              className="space-y-4"
              onSubmit={(e) => {
                setFormError(null);
                void handleSubmit((values) => createMutation.mutate(values))(e);
              }}
              noValidate
            >
              {formError && <Alert variant="destructive">{formError}</Alert>}

              <div className="grid gap-4 sm:grid-cols-2">
                <div className="space-y-1.5 sm:col-span-2">
                  <Label htmlFor="ticket-title">{t('tickets.fieldTitle')}</Label>
                  <Input
                    id="ticket-title"
                    placeholder={t('tickets.fieldTitlePlaceholder')}
                    {...register('title')}
                  />
                  {errors.title?.message && (
                    <p className="text-xs text-destructive">{t(errors.title.message)}</p>
                  )}
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="ticket-priority">{t('tickets.fieldPriority')}</Label>
                  <select
                    id="ticket-priority"
                    {...register('priority')}
                    className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  >
                    {TICKET_PRIORITIES.map((priority) => (
                      <option key={priority} value={priority}>
                        {t(`tickets.priorities.${priority}`)}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="ticket-category">{t('tickets.fieldCategory')}</Label>
                  <select
                    id="ticket-category"
                    {...register('categoryId')}
                    className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  >
                    <option value="">{t('tickets.noCategory')}</option>
                    {categoriesQuery.data?.map((category) => (
                      <option key={category.id} value={category.id}>
                        {category.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1.5 sm:col-span-2">
                  <Label htmlFor="ticket-description">{t('tickets.fieldDescription')}</Label>
                  <textarea
                    id="ticket-description"
                    rows={4}
                    placeholder={t('tickets.fieldDescriptionPlaceholder')}
                    {...register('description')}
                    className="flex w-full rounded-md border border-input bg-background px-3 py-2 text-sm shadow-xs placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  />
                  {errors.description?.message && (
                    <p className="text-xs text-destructive">{t(errors.description.message)}</p>
                  )}
                </div>
              </div>

              <Button type="submit" disabled={createMutation.isPending}>
                {createMutation.isPending ? t('tickets.creating') : t('tickets.submitCreate')}
              </Button>
            </form>
          </CardContent>
        </Card>
      )}

      <Card>
        <CardContent className="p-4">
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
            <div className="relative">
              <Search
                className="pointer-events-none absolute left-3 top-2.5 h-4 w-4 text-muted-foreground"
                aria-hidden="true"
              />
              <Input
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value);
                  setPage(1);
                }}
                placeholder={t('tickets.searchPlaceholder')}
                className="pl-9"
              />
            </div>

            <select
              aria-label={t('tickets.filterStatus')}
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value as TicketStatus | '');
                setPage(1);
              }}
              className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            >
              <option value="">{t('tickets.allStatuses')}</option>
              {TICKET_STATUSES.map((status) => (
                <option key={status} value={status}>
                  {t(`tickets.statuses.${status}`)}
                </option>
              ))}
            </select>

            <select
              aria-label={t('tickets.filterPriority')}
              value={priorityFilter}
              onChange={(e) => {
                setPriorityFilter(e.target.value as TicketPriority | '');
                setPage(1);
              }}
              className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            >
              <option value="">{t('tickets.allPriorities')}</option>
              {TICKET_PRIORITIES.map((priority) => (
                <option key={priority} value={priority}>
                  {t(`tickets.priorities.${priority}`)}
                </option>
              ))}
            </select>

            <select
              aria-label={t('tickets.filterCategory')}
              value={categoryFilter}
              onChange={(e) => {
                setCategoryFilter(e.target.value);
                setPage(1);
              }}
              className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            >
              <option value="">{t('tickets.allCategories')}</option>
              {categoriesQuery.data?.map((category) => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </select>
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardContent className="p-0">
          {ticketsQuery.isLoading ? (
            <div className="p-6 text-sm text-muted-foreground">{t('tickets.loading')}</div>
          ) : !ticketsQuery.data?.items.length ? (
            <div className="p-8 text-center text-sm text-muted-foreground">
              {t('tickets.empty')}
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-border bg-muted/40 text-xs uppercase text-muted-foreground">
                  <tr>
                    <th className="px-5 py-3 font-medium">{t('tickets.colCode')}</th>
                    <th className="px-5 py-3 font-medium">{t('tickets.colTitle')}</th>
                    <th className="px-5 py-3 font-medium">{t('tickets.colStatus')}</th>
                    <th className="px-5 py-3 font-medium">{t('tickets.colPriority')}</th>
                    <th className="px-5 py-3 font-medium">{t('tickets.colSla')}</th>
                    <th className="px-5 py-3 font-medium">{t('tickets.colAssignee')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {ticketsQuery.data.items.map((ticket) => (
                    <tr key={ticket.id} className="hover:bg-muted/20">
                      <td className="px-5 py-3.5 font-mono text-xs font-semibold text-primary">
                        <Link to={`/tickets/${ticket.id}`} className="hover:underline">
                          {ticket.code}
                        </Link>
                      </td>
                      <td className="px-5 py-3.5">
                        <Link
                          to={`/tickets/${ticket.id}`}
                          className="font-medium hover:text-primary hover:underline"
                        >
                          {ticket.title}
                        </Link>
                        {ticket.category && (
                          <div className="mt-0.5 text-xs text-muted-foreground">
                            {ticket.category.name}
                          </div>
                        )}
                      </td>
                      <td className="px-5 py-3.5">
                        <Badge variant={statusBadgeVariant(ticket.status)}>
                          {t(`tickets.statuses.${ticket.status}`)}
                        </Badge>
                      </td>
                      <td className="px-5 py-3.5">
                        <Badge variant={priorityBadgeVariant(ticket.priority)}>
                          {t(`tickets.priorities.${ticket.priority}`)}
                        </Badge>
                      </td>
                      <td className="px-5 py-3.5">
                        <Badge variant={slaBadgeVariant(ticket.slaStatus)}>
                          {t(`tickets.slaStatuses.${ticket.slaStatus}`)}
                        </Badge>
                      </td>
                      <td className="px-5 py-3.5 text-muted-foreground">
                        {ticket.assignedAgent?.fullName ?? t('tickets.unassigned')}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </CardContent>
      </Card>

      {ticketsQuery.data && ticketsQuery.data.totalPages > 1 && (
        <div className="flex items-center justify-between text-sm">
          <span className="text-muted-foreground">
            {t('tickets.pagination', {
              page: ticketsQuery.data.page,
              totalPages: ticketsQuery.data.totalPages,
              totalCount: ticketsQuery.data.totalCount,
            })}
          </span>
          <div className="flex gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={page <= 1}
              onClick={() => setPage((p) => Math.max(1, p - 1))}
            >
              {t('tickets.prevPage')}
            </Button>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={page >= ticketsQuery.data.totalPages}
              onClick={() => setPage((p) => p + 1)}
            >
              {t('tickets.nextPage')}
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}
