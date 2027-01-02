import {
  Building2,
  Clock,
  LayoutDashboard,
  LogOut,
  Ticket,
  Users,
} from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { LanguageSwitcher } from '@/components/layout/LanguageSwitcher';
import { ThemeToggle } from '@/components/layout/ThemeToggle';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { useAuth } from '@/features/auth/AuthContext';
import { NotificationBell } from '@/features/notifications/NotificationBell';
import { RealtimeToastContainer } from '@/features/notifications/RealtimeToastContainer';
import { cn } from '@/lib/utils';
import { STAFF_ROLES } from '@/types/auth';

/**
 * Main authenticated application chrome: RBAC-aware sidebar navigation, tenant badge,
 * SignalR notification bell, 4-locale language switcher, dark/light toggle, and floating toasts.
 */
export function AppShell() {
  const { user, logout } = useAuth();
  const { t } = useTranslation();
  const navigate = useNavigate();

  const isStaff = user ? STAFF_ROLES.includes(user.role) : false;

  async function handleLogout() {
    await logout();
    navigate('/login', { replace: true });
  }

  return (
    <div className="flex min-h-screen bg-background text-foreground">
      <aside className="hidden w-64 shrink-0 flex-col border-r border-border bg-card md:flex">
        <div className="flex items-center gap-2.5 border-b border-border px-5 py-4">
          <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary text-primary-foreground font-bold">
            S
          </div>
          <div className="min-w-0">
            <div className="truncate font-semibold leading-tight">{t('brand.name')}</div>
            <div className="truncate text-xs text-muted-foreground">
              {user?.organization.name}
            </div>
          </div>
        </div>

        <nav className="flex-1 space-y-1 p-3">
          <NavLink
            to="/"
            end
            className={({ isActive }) =>
              cn(
                'flex items-center gap-2.5 rounded-md px-3 py-2 text-sm font-medium transition-colors',
                isActive
                  ? 'bg-primary text-primary-foreground'
                  : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
              )
            }
          >
            <LayoutDashboard className="h-4 w-4" aria-hidden="true" />
            <span>{t('nav.overview')}</span>
          </NavLink>

          <NavLink
            to="/tickets"
            className={({ isActive }) =>
              cn(
                'flex items-center gap-2.5 rounded-md px-3 py-2 text-sm font-medium transition-colors',
                isActive
                  ? 'bg-primary text-primary-foreground'
                  : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
              )
            }
          >
            <Ticket className="h-4 w-4" aria-hidden="true" />
            <span>{t('nav.tickets')}</span>
          </NavLink>

          {isStaff && (
            <>
              <NavLink
                to="/team"
                className={({ isActive }) =>
                  cn(
                    'flex items-center gap-2.5 rounded-md px-3 py-2 text-sm font-medium transition-colors',
                    isActive
                      ? 'bg-primary text-primary-foreground'
                      : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
                  )
                }
              >
                <Users className="h-4 w-4" aria-hidden="true" />
                <span>{t('nav.team')}</span>
              </NavLink>

              <NavLink
                to="/sla-policies"
                className={({ isActive }) =>
                  cn(
                    'flex items-center gap-2.5 rounded-md px-3 py-2 text-sm font-medium transition-colors',
                    isActive
                      ? 'bg-primary text-primary-foreground'
                      : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground',
                  )
                }
              >
                <Clock className="h-4 w-4" aria-hidden="true" />
                <span>{t('nav.sla')}</span>
              </NavLink>
            </>
          )}
        </nav>

        <div className="border-t border-border p-4 space-y-3">
          {user && (
            <div className="space-y-1">
              <div className="truncate text-sm font-medium">{user.fullName}</div>
              <div className="truncate text-xs text-muted-foreground">{user.email}</div>
              <Badge variant="secondary">{t(`roles.${user.role}`)}</Badge>
            </div>
          )}
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="w-full justify-start"
            onClick={() => {
              void handleLogout();
            }}
          >
            <LogOut className="h-4 w-4" aria-hidden="true" />
            <span>{t('nav.signOut')}</span>
          </Button>
        </div>
      </aside>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="border-b border-border bg-card/70 backdrop-blur-sm">
          <div className="flex flex-wrap items-center justify-between gap-3 px-6 py-3.5">
            <div className="flex items-center gap-2 text-sm text-muted-foreground">
              <Building2 className="h-4 w-4 text-primary" aria-hidden="true" />
              <span className="font-medium text-foreground">{user?.organization.name}</span>
              <span className="font-mono text-xs">/{user?.organization.slug}</span>
            </div>

            <div className="flex items-center gap-2">
              <NotificationBell />
              <LanguageSwitcher />
              <ThemeToggle />
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="md:hidden"
                onClick={() => {
                  void handleLogout();
                }}
              >
                <LogOut className="h-4 w-4" aria-hidden="true" />
              </Button>
            </div>
          </div>
        </header>

        <main className="mx-auto w-full max-w-6xl flex-1 px-6 py-8">
          <Outlet />
        </main>
        <RealtimeToastContainer />
      </div>
    </div>
  );
}
