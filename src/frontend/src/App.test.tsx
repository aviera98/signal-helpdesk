import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import App from '@/App';
import { AuthProvider } from '@/features/auth/AuthContext';
import { saveAuthSession } from '@/features/auth/authStorage';
import i18n from '@/i18n';
import { ThemeProvider } from '@/providers/ThemeProvider';
import type { AuthResponse } from '@/types/auth';

function renderWithRouter(initialEntries: string[] = ['/']) {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
    },
  });

  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <QueryClientProvider client={queryClient}>
        <ThemeProvider>
          <AuthProvider>
            <App />
          </AuthProvider>
        </ThemeProvider>
      </QueryClientProvider>
    </MemoryRouter>,
  );
}

describe('Signal Helpdesk Stage 1 — Auth, RBAC, Theme & 4-Locale i18n', () => {
  beforeEach(async () => {
    window.localStorage.clear();
    window.sessionStorage.clear();
    vi.restoreAllMocks();
    await i18n.changeLanguage('en');
  });

  it('redirects unauthenticated users to /login and switches across all 4 locales + dark/light theme', async () => {
    const user = userEvent.setup();
    renderWithRouter(['/']);

    expect(screen.getByText('Sign in to Signal Helpdesk')).toBeInTheDocument();

    const languageSelect = screen.getByRole('combobox');

    await user.selectOptions(languageSelect, 'es');
    expect(screen.getByText('Iniciar sesión en Signal Helpdesk')).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('es');

    await user.selectOptions(languageSelect, 'pt');
    expect(screen.getByText('Entrar no Signal Helpdesk')).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('pt');

    await user.selectOptions(languageSelect, 'zh-CN');
    expect(screen.getByText('登录 Signal Helpdesk')).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('zh-CN');

    const initialIsDark = document.documentElement.classList.contains('dark');
    await user.click(screen.getByRole('button', { name: /切换颜色主题/i }));
    expect(document.documentElement.classList.contains('dark')).toBe(!initialIsDark);
  });

  it('blocks Requester role from accessing /team via RoleGuard', async () => {
    const requesterSession: AuthResponse = {
      accessToken: 'fake-access-token',
      accessTokenExpiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      refreshToken: 'fake-refresh-token',
      user: {
        id: 'u-req',
        email: 'customer@acme.test',
        fullName: 'Casey Customer',
        role: 'Requester',
        organization: { id: 'org-1', name: 'Acme Ops', slug: 'acme-ops' },
      },
    };
    saveAuthSession(requesterSession);

    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(requesterSession.user), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      }),
    );

    renderWithRouter(['/team']);

    await waitFor(() => {
      expect(screen.getByText('Staff access required')).toBeInTheDocument();
    });
  });

  it('allows Owner role to view /team members directory and add-member form', async () => {
    const ownerSession: AuthResponse = {
      accessToken: 'fake-owner-token',
      accessTokenExpiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      refreshToken: 'fake-refresh-token',
      user: {
        id: 'u-owner',
        email: 'owner@acme.test',
        fullName: 'Alice Owner',
        role: 'Owner',
        organization: { id: 'org-1', name: 'Acme Ops', slug: 'acme-ops' },
      },
    };
    saveAuthSession(ownerSession);

    vi.spyOn(globalThis, 'fetch').mockImplementation((input) => {
      const url = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
      if (url.includes('/api/v1/auth/me')) {
        return Promise.resolve(
          new Response(JSON.stringify(ownerSession.user), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      if (url.includes('/api/v1/organization/members')) {
        return Promise.resolve(
          new Response(
            JSON.stringify([
              {
                memberId: 'm-1',
                userId: 'u-owner',
                email: 'owner@acme.test',
                fullName: 'Alice Owner',
                role: 'Owner',
                isActive: true,
                joinedAtUtc: new Date().toISOString(),
              },
            ]),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          ),
        );
      }
      return Promise.resolve(new Response('{}', { status: 200 }));
    });

    renderWithRouter(['/team']);

    await waitFor(() => {
      expect(screen.getByText('Add organization member')).toBeInTheDocument();
      expect(screen.getAllByText('owner@acme.test').length).toBeGreaterThan(0);
    });
  });

  it('shows Internal Note toggle on /tickets/:id for Agent but hides it for Requester', async () => {
    const mockTicket = {
      id: 't-1001',
      code: 'SIG-1001',
      title: 'Production webhook 502 error',
      description: 'Seeing intermittent 502 responses.',
      status: 'Open',
      priority: 'Critical',
      slaStatus: 'AtRisk',
      resolutionDueAtUtc: new Date(Date.now() + 3600_000).toISOString(),
      category: { id: 'cat-1', name: 'Technical Incident', colorHex: '#ef4444' },
      requester: { id: 'u-req', fullName: 'Casey Customer', email: 'customer@acme.test' },
      assignedAgent: null,
      firstRespondedAtUtc: null,
      resolvedAtUtc: null,
      closedAtUtc: null,
      createdAtUtc: new Date().toISOString(),
      updatedAtUtc: new Date().toISOString(),
    };

    const agentSession: AuthResponse = {
      accessToken: 'fake-agent-token',
      accessTokenExpiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      refreshToken: 'fake-refresh-token',
      user: {
        id: 'u-agent',
        email: 'agent@acme.test',
        fullName: 'Elena Agent',
        role: 'Agent',
        organization: { id: 'org-1', name: 'Acme Ops', slug: 'acme-ops' },
      },
    };
    saveAuthSession(agentSession);

    vi.spyOn(globalThis, 'fetch').mockImplementation((input) => {
      const url = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
      if (url.includes('/api/v1/auth/me')) {
        return Promise.resolve(
          new Response(JSON.stringify(agentSession.user), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      if (url.includes('/api/v1/tickets/t-1001/comments')) {
        return Promise.resolve(
          new Response(
            JSON.stringify([
              {
                id: 'c-1',
                ticketId: 't-1001',
                author: { id: 'u-agent', fullName: 'Elena Agent', email: 'agent@acme.test' },
                body: 'Internal diagnostic note',
                isInternal: true,
                createdAtUtc: new Date().toISOString(),
              },
            ]),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          ),
        );
      }
      if (url.includes('/api/v1/tickets/t-1001')) {
        return Promise.resolve(
          new Response(JSON.stringify(mockTicket), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      if (url.includes('/api/v1/organization/members')) {
        return Promise.resolve(
          new Response(JSON.stringify([]), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      if (url.includes('/api/v1/notifications')) {
        return Promise.resolve(
          new Response(
            JSON.stringify({
              items: [
                {
                  id: 'n-1',
                  ticketId: 't-1001',
                  type: 'TicketReplyReceived',
                  title: 'SIG-1001',
                  message: 'New public reply',
                  isRead: false,
                  createdAtUtc: new Date().toISOString(),
                },
              ],
              unreadCount: 1,
            }),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          ),
        );
      }
      return Promise.resolve(new Response('{}', { status: 200 }));
    });

    const { unmount } = renderWithRouter(['/tickets/t-1001']);

    await waitFor(() => {
      expect(screen.getByText('SIG-1001')).toBeInTheDocument();
      expect(screen.getByRole('button', { name: /Internal Note/i })).toBeInTheDocument();
      expect(screen.getByText('Internal diagnostic note')).toBeInTheDocument();
      expect(screen.getByTestId('unread-notifications-badge')).toHaveTextContent('1');
    });

    unmount();

    // Now test as Requester: Internal Note toggle must NOT render
    const requesterSession: AuthResponse = {
      ...agentSession,
      user: {
        ...agentSession.user,
        id: 'u-req',
        email: 'customer@acme.test',
        fullName: 'Casey Customer',
        role: 'Requester',
      },
    };
    saveAuthSession(requesterSession);

    vi.spyOn(globalThis, 'fetch').mockImplementation((input) => {
      const url = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
      if (url.includes('/api/v1/auth/me')) {
        return Promise.resolve(
          new Response(JSON.stringify(requesterSession.user), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      if (url.includes('/api/v1/tickets/t-1001/comments')) {
        return Promise.resolve(
          new Response(JSON.stringify([]), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      if (url.includes('/api/v1/tickets/t-1001')) {
        return Promise.resolve(
          new Response(JSON.stringify(mockTicket), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      return Promise.resolve(new Response('{}', { status: 200 }));
    });

    renderWithRouter(['/tickets/t-1001']);

    await waitFor(() => {
      expect(screen.getByText('SIG-1001')).toBeInTheDocument();
    });
    expect(screen.queryByRole('button', { name: /Internal Note/i })).not.toBeInTheDocument();
  });

  it('renders Redis-cached Operational Dashboard KPIs on / for Staff', async () => {
    const ownerSession: AuthResponse = {
      accessToken: 'fake-owner-token',
      accessTokenExpiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
      refreshToken: 'fake-refresh-token',
      user: {
        id: 'u-owner',
        email: 'owner@acme.test',
        fullName: 'Alice Owner',
        role: 'Owner',
        organization: { id: 'org-1', name: 'Acme Ops', slug: 'acme-ops' },
      },
    };
    saveAuthSession(ownerSession);

    vi.spyOn(globalThis, 'fetch').mockImplementation((input) => {
      const url = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
      if (url.includes('/api/v1/auth/me')) {
        return Promise.resolve(
          new Response(JSON.stringify(ownerSession.user), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      if (url.includes('/api/v1/dashboard/summary')) {
        return Promise.resolve(
          new Response(
            JSON.stringify({
              totalTickets: 12,
              openCount: 4,
              inProgressCount: 3,
              waitingOnCustomerCount: 1,
              resolvedCount: 2,
              closedCount: 2,
              slaOnTrackCount: 6,
              slaAtRiskCount: 1,
              slaBreachedCount: 1,
              slaMetCount: 4,
              slaCompliancePercent: 91.7,
              averageResolutionMinutes: 42.5,
              byPriority: [
                { priority: 'Critical', count: 2 },
                { priority: 'High', count: 5 },
              ],
              agentWorkload: [{ agentId: 'a-1', agentName: 'Elena Agent', activeTickets: 3 }],
              computedAtUtc: new Date().toISOString(),
              servedFromCache: true,
            }),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          ),
        );
      }
      if (url.includes('/api/v1/notifications')) {
        return Promise.resolve(
          new Response(JSON.stringify({ items: [], unreadCount: 0 }), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      return Promise.resolve(new Response('{}', { status: 200 }));
    });

    renderWithRouter(['/']);

    await waitFor(() => {
      expect(screen.getByText('Cached (Redis)')).toBeInTheDocument();
      expect(screen.getByText('91.7%')).toBeInTheDocument();
      expect(screen.getByText('42.5m')).toBeInTheDocument();
      expect(screen.getByText('Elena Agent')).toBeInTheDocument();
    });
  });
});
