import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Eye, History, Lock, MessageSquare, Send } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useParams } from 'react-router-dom';
import { ApiError } from '@/api/httpClient';
import { Alert } from '@/components/ui/alert';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import { useAuth } from '@/features/auth/AuthContext';
import { useRealtime } from '@/features/realtime/RealtimeContext';
import { getOrganizationMembersApi } from '@/features/team/teamApi';
import {
  addTicketCommentApi,
  assignTicketApi,
  changeTicketPriorityApi,
  changeTicketStatusApi,
  getTicketActivitiesApi,
  getTicketByIdApi,
  getTicketCommentsApi,
} from '@/features/tickets/ticketsApi';
import { priorityBadgeVariant, slaBadgeVariant, statusBadgeVariant } from '@/pages/TicketsPage';
import { STAFF_ROLES } from '@/types/auth';
import {
  TICKET_PRIORITIES,
  type TicketPriority,
  type TicketStatus,
} from '@/types/ticket';

/**
 * Mirrors the domain's RBAC ticket state machine (`Ticket.CanTransition`) on the client
 * so dropdown controls only offer valid next transitions; the backend remains the source of truth.
 */
function getAllowedNextStatuses(current: TicketStatus, isStaff: boolean): TicketStatus[] {
  if (!isStaff) {
    return current === 'Resolved' ? ['Closed', 'InProgress'] : [];
  }

  switch (current) {
    case 'Open':
      return ['InProgress', 'WaitingOnCustomer', 'Resolved', 'Closed'];
    case 'InProgress':
      return ['WaitingOnCustomer', 'Resolved', 'Closed'];
    case 'WaitingOnCustomer':
      return ['InProgress', 'Resolved', 'Closed'];
    case 'Resolved':
      return ['InProgress', 'Closed'];
    case 'Closed':
      return ['InProgress'];
  }
}

/**
 * Split-view ticket workspace featuring live SignalR room membership, agent collision detection,
 * public vs. staff-only internal notes, live typing indicators, RBAC metadata controls, and audit timeline.
 */
export function TicketDetailPage() {
  const { ticketId = '' } = useParams();
  const { user } = useAuth();
  const { t } = useTranslation();
  const queryClient = useQueryClient();

  const isStaff = user ? STAFF_ROLES.includes(user.role) : false;
  const {
    connectionState,
    presenceByTicket,
    typingByTicket,
    joinTicketRoom,
    leaveTicketRoom,
    notifyTyping,
  } = useRealtime();

  const [activeTab, setActiveTab] = useState<'conversation' | 'timeline'>('conversation');
  const [commentBody, setCommentBody] = useState('');
  const [isInternalNote, setIsInternalNote] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  // Subscribe to the SignalR ticket room (:staff for staff, :public for requesters) while viewing
  // this ticket so presence, typing, and live comments arrive in real time; leave cleanly on unmount.
  useEffect(() => {
    if (!ticketId || connectionState !== 'connected') {
      return;
    }

    void joinTicketRoom(ticketId);
    return () => {
      void leaveTicketRoom(ticketId);
    };
  }, [ticketId, connectionState, joinTicketRoom, leaveTicketRoom]);

  const liveViewers = presenceByTicket[ticketId] ?? [];
  const otherViewers = liveViewers.filter((v) => v.userId !== user?.id);
  const typingUsers = (typingByTicket[ticketId] ?? []).filter((u) => u.userId !== user?.id);

  const ticketQuery = useQuery({
    queryKey: ['ticket', ticketId],
    queryFn: () => getTicketByIdApi(ticketId),
    enabled: Boolean(ticketId),
  });

  const commentsQuery = useQuery({
    queryKey: ['ticket-comments', ticketId],
    queryFn: () => getTicketCommentsApi(ticketId),
    enabled: Boolean(ticketId),
  });

  const activitiesQuery = useQuery({
    queryKey: ['ticket-activities', ticketId],
    queryFn: () => getTicketActivitiesApi(ticketId),
    enabled: Boolean(ticketId) && activeTab === 'timeline',
  });

  const membersQuery = useQuery({
    queryKey: ['organization-members', user?.organization.id],
    queryFn: getOrganizationMembersApi,
    enabled: isStaff,
  });

  const staffMembers = membersQuery.data?.filter((m) => STAFF_ROLES.includes(m.role)) ?? [];

  async function refreshTicketQueries() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['ticket', ticketId] }),
      queryClient.invalidateQueries({ queryKey: ['ticket-comments', ticketId] }),
      queryClient.invalidateQueries({ queryKey: ['ticket-activities', ticketId] }),
      queryClient.invalidateQueries({ queryKey: ['tickets'] }),
    ]);
  }

  function handleMutationError(err: unknown) {
    setActionError(
      err instanceof ApiError && err.errorCode
        ? t(`errors.${err.errorCode}`, { defaultValue: t('errors.generic') })
        : t('errors.generic'),
    );
  }

  const statusMutation = useMutation({
    mutationFn: (status: TicketStatus) => changeTicketStatusApi(ticketId, status),
    onSuccess: refreshTicketQueries,
    onError: handleMutationError,
  });

  const priorityMutation = useMutation({
    mutationFn: (priority: TicketPriority) => changeTicketPriorityApi(ticketId, priority),
    onSuccess: refreshTicketQueries,
    onError: handleMutationError,
  });

  const assignMutation = useMutation({
    mutationFn: (agentId: string | null) => assignTicketApi(ticketId, agentId),
    onSuccess: refreshTicketQueries,
    onError: handleMutationError,
  });

  const commentMutation = useMutation({
    mutationFn: () =>
      addTicketCommentApi(ticketId, {
        body: commentBody.trim(),
        isInternal: isStaff && isInternalNote,
      }),
    onSuccess: async () => {
      setCommentBody('');
      notifyTyping(ticketId, false, isStaff && isInternalNote);
      setActionError(null);
      await refreshTicketQueries();
    },
    onError: handleMutationError,
  });

  if (ticketQuery.isLoading) {
    return <div className="text-sm text-muted-foreground">{t('tickets.loading')}</div>;
  }

  if (ticketQuery.isError || !ticketQuery.data) {
    return (
      <div className="space-y-4">
        <Link
          to="/tickets"
          className="inline-flex items-center gap-1.5 text-sm text-muted-foreground hover:text-foreground"
        >
          <ArrowLeft className="h-4 w-4" aria-hidden="true" />
          <span>{t('tickets.backToList')}</span>
        </Link>
        <Alert variant="destructive">{t('errors.Ticket.NotFound')}</Alert>
      </div>
    );
  }

  const ticket = ticketQuery.data;
  const nextStatuses = getAllowedNextStatuses(ticket.status, isStaff);

  return (
    <div className="space-y-6">
      <Link
        to="/tickets"
        className="inline-flex items-center gap-1.5 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeft className="h-4 w-4" aria-hidden="true" />
        <span>{t('tickets.backToList')}</span>
      </Link>

      {actionError && <Alert variant="destructive">{actionError}</Alert>}

      {isStaff && otherViewers.length > 0 && (
        <Alert className="flex flex-wrap items-center gap-2 border-primary/40 bg-primary/10 text-foreground">
          <Eye className="h-4 w-4 text-primary" aria-hidden="true" />
          <span className="font-medium">{t('realtime.collisionWarning')}</span>
          <span>{otherViewers.map((v) => v.fullName).join(', ')}</span>
        </Alert>
      )}

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          <Card>
            <CardHeader className="space-y-3">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-mono text-sm font-semibold text-primary">{ticket.code}</span>
                <Badge variant={statusBadgeVariant(ticket.status)}>
                  {t(`tickets.statuses.${ticket.status}`)}
                </Badge>
                <Badge variant={priorityBadgeVariant(ticket.priority)}>
                  {t(`tickets.priorities.${ticket.priority}`)}
                </Badge>
                <Badge variant={slaBadgeVariant(ticket.slaStatus)}>
                  {t('tickets.colSla')}: {t(`tickets.slaStatuses.${ticket.slaStatus}`)}
                </Badge>
                {ticket.category && <Badge variant="outline">{ticket.category.name}</Badge>}
              </div>
              <CardTitle className="text-xl">{ticket.title}</CardTitle>
              <CardDescription className="whitespace-pre-wrap text-foreground/90 leading-relaxed">
                {ticket.description}
              </CardDescription>
            </CardHeader>
          </Card>

          <div className="flex items-center gap-2 border-b border-border pb-2">
            <Button
              type="button"
              size="sm"
              variant={activeTab === 'conversation' ? 'default' : 'ghost'}
              onClick={() => setActiveTab('conversation')}
            >
              <MessageSquare className="h-4 w-4" aria-hidden="true" />
              <span>{t('tickets.tabConversation')}</span>
            </Button>
            <Button
              type="button"
              size="sm"
              variant={activeTab === 'timeline' ? 'default' : 'ghost'}
              onClick={() => setActiveTab('timeline')}
            >
              <History className="h-4 w-4" aria-hidden="true" />
              <span>{t('tickets.tabTimeline')}</span>
            </Button>
          </div>

          {activeTab === 'conversation' ? (
            <div className="space-y-4">
              {commentsQuery.data?.length ? (
                commentsQuery.data.map((comment) => (
                  <Card
                    key={comment.id}
                    className={
                      comment.isInternal
                        ? 'border-amber-500/40 bg-amber-500/10'
                        : undefined
                    }
                  >
                    <CardHeader className="pb-2">
                      <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
                        <div className="flex items-center gap-2">
                          <span className="font-semibold text-foreground">
                            {comment.author.fullName}
                          </span>
                          {comment.isInternal && (
                            <Badge variant="warning" className="gap-1">
                              <Lock className="h-3 w-3" aria-hidden="true" />
                              <span>{t('tickets.internalNoteBadge')}</span>
                            </Badge>
                          )}
                        </div>
                        <span className="text-muted-foreground">
                          {new Date(comment.createdAtUtc).toLocaleString()}
                        </span>
                      </div>
                    </CardHeader>
                    <CardContent>
                      <p className="whitespace-pre-wrap text-sm leading-relaxed">{comment.body}</p>
                    </CardContent>
                  </Card>
                ))
              ) : (
                <Card>
                  <CardContent className="p-6 text-sm text-muted-foreground">
                    {t('tickets.noComments')}
                  </CardContent>
                </Card>
              )}

              <Card>
                <CardContent className="space-y-3 p-5">
                  {isStaff && (
                    <div className="flex items-center gap-2">
                      <Button
                        type="button"
                        size="sm"
                        variant={!isInternalNote ? 'default' : 'outline'}
                        onClick={() => {
                          setIsInternalNote(false);
                          notifyTyping(ticketId, commentBody.trim().length > 0, false);
                        }}
                      >
                        {t('tickets.publicReplyMode')}
                      </Button>
                      <Button
                        type="button"
                        size="sm"
                        variant={isInternalNote ? 'secondary' : 'outline'}
                        onClick={() => {
                          setIsInternalNote(true);
                          notifyTyping(ticketId, commentBody.trim().length > 0, true);
                        }}
                      >
                        <Lock className="h-3.5 w-3.5" aria-hidden="true" />
                        <span>{t('tickets.internalNoteMode')}</span>
                      </Button>
                    </div>
                  )}

                  <textarea
                    rows={3}
                    value={commentBody}
                    onChange={(e) => {
                      const next = e.target.value;
                      setCommentBody(next);
                      notifyTyping(ticketId, next.trim().length > 0, isStaff && isInternalNote);
                    }}
                    onBlur={() => notifyTyping(ticketId, false, isStaff && isInternalNote)}
                    placeholder={
                      isStaff && isInternalNote
                        ? t('tickets.internalNotePlaceholder')
                        : t('tickets.publicReplyPlaceholder')
                    }
                    className="flex w-full rounded-md border border-input bg-background px-3 py-2 text-sm shadow-xs placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  />

                  {typingUsers.length > 0 && (
                    <p className="text-xs text-muted-foreground">
                      {t('realtime.typingIndicator', {
                        names: typingUsers.map((u) => u.fullName).join(', '),
                      })}
                    </p>
                  )}

                  <div className="flex justify-end">
                    <Button
                      type="button"
                      disabled={!commentBody.trim() || commentMutation.isPending}
                      onClick={() => commentMutation.mutate()}
                    >
                      <Send className="h-4 w-4" aria-hidden="true" />
                      <span>
                        {isStaff && isInternalNote
                          ? t('tickets.postInternalNote')
                          : t('tickets.postReply')}
                      </span>
                    </Button>
                  </div>
                </CardContent>
              </Card>
            </div>
          ) : (
            <Card>
              <CardContent className="divide-y divide-border p-0">
                {activitiesQuery.data?.map((activity) => (
                  <div key={activity.id} className="flex items-center justify-between gap-4 px-5 py-3.5 text-sm">
                    <div>
                      <span className="font-medium">
                        {activity.actor?.fullName ?? t('tickets.systemActor')}
                      </span>{' '}
                      <span className="text-muted-foreground">
                        {t(`tickets.activities.${activity.activityType}`, {
                          defaultValue: activity.activityType,
                        })}
                      </span>
                    </div>
                    <span className="shrink-0 text-xs text-muted-foreground">
                      {new Date(activity.createdAtUtc).toLocaleString()}
                    </span>
                  </div>
                ))}
              </CardContent>
            </Card>
          )}
        </div>

        <aside className="space-y-4">
          <Card>
            <CardHeader>
              <CardTitle className="text-base">{t('tickets.detailsPanel')}</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4 text-sm">
              <div className="space-y-1.5">
                <Label>{t('tickets.colStatus')}</Label>
                {nextStatuses.length > 0 ? (
                  <select
                    aria-label={t('tickets.colStatus')}
                    value={ticket.status}
                    disabled={statusMutation.isPending}
                    onChange={(e) => {
                      setActionError(null);
                      statusMutation.mutate(e.target.value as TicketStatus);
                    }}
                    className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  >
                    <option value={ticket.status}>{t(`tickets.statuses.${ticket.status}`)}</option>
                    {nextStatuses.map((status) => (
                      <option key={status} value={status}>
                        {t(`tickets.statuses.${status}`)}
                      </option>
                    ))}
                  </select>
                ) : (
                  <div>
                    <Badge variant={statusBadgeVariant(ticket.status)}>
                      {t(`tickets.statuses.${ticket.status}`)}
                    </Badge>
                  </div>
                )}
              </div>

              {isStaff && (
                <>
                  <div className="space-y-1.5">
                    <Label>{t('tickets.colPriority')}</Label>
                    <select
                      aria-label={t('tickets.colPriority')}
                      value={ticket.priority}
                      disabled={priorityMutation.isPending}
                      onChange={(e) => {
                        setActionError(null);
                        priorityMutation.mutate(e.target.value as TicketPriority);
                      }}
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
                    <Label>{t('tickets.colAssignee')}</Label>
                    <select
                      aria-label={t('tickets.colAssignee')}
                      value={ticket.assignedAgent?.id ?? ''}
                      disabled={assignMutation.isPending}
                      onChange={(e) => {
                        setActionError(null);
                        assignMutation.mutate(e.target.value || null);
                      }}
                      className="flex h-9 w-full rounded-md border border-input bg-background px-3 py-1 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                    >
                      <option value="">{t('tickets.unassigned')}</option>
                      {staffMembers.map((member) => (
                        <option key={member.userId} value={member.userId}>
                          {member.fullName}
                        </option>
                      ))}
                    </select>
                  </div>
                </>
              )}

              <div className="border-t border-border pt-3 space-y-2 text-xs text-muted-foreground">
                <div>
                  <span className="font-medium text-foreground">{t('tickets.requesterLabel')}: </span>
                  {ticket.requester.fullName}
                </div>
                <div>
                  <span className="font-medium text-foreground">{t('tickets.createdAtLabel')}: </span>
                  {new Date(ticket.createdAtUtc).toLocaleString()}
                </div>
                {ticket.firstRespondedAtUtc && (
                  <div>
                    <span className="font-medium text-foreground">
                      {t('tickets.firstResponseLabel')}:{' '}
                    </span>
                    {new Date(ticket.firstRespondedAtUtc).toLocaleString()}
                  </div>
                )}
                {ticket.resolutionDueAtUtc && (
                  <div>
                    <span className="font-medium text-foreground">
                      {t('tickets.slaDueLabel')}:{' '}
                    </span>
                    {new Date(ticket.resolutionDueAtUtc).toLocaleString()}
                  </div>
                )}
              </div>
            </CardContent>
          </Card>
        </aside>
      </div>
    </div>
  );
}
