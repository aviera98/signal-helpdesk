import { Navigate, Route, Routes } from 'react-router-dom';
import { AppShell } from '@/layouts/AppShell';
import { LoginPage } from '@/pages/LoginPage';
import { OverviewPage } from '@/pages/OverviewPage';
import { RegisterOrganizationPage } from '@/pages/RegisterOrganizationPage';
import { SlaPoliciesPage } from '@/pages/SlaPoliciesPage';
import { TeamMembersPage } from '@/pages/TeamMembersPage';
import { TicketDetailPage } from '@/pages/TicketDetailPage';
import { TicketsPage } from '@/pages/TicketsPage';
import { ProtectedRoute } from '@/routes/ProtectedRoute';
import { RoleGuard } from '@/routes/RoleGuard';
import { STAFF_ROLES } from '@/types/auth';

export function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterOrganizationPage />} />

      <Route
        element={
          <ProtectedRoute>
            <AppShell />
          </ProtectedRoute>
        }
      >
        <Route path="/" element={<OverviewPage />} />
        <Route path="/tickets" element={<TicketsPage />} />
        <Route path="/tickets/:ticketId" element={<TicketDetailPage />} />
        <Route
          path="/team"
          element={
            <RoleGuard allowedRoles={STAFF_ROLES}>
              <TeamMembersPage />
            </RoleGuard>
          }
        />
        <Route
          path="/sla-policies"
          element={
            <RoleGuard allowedRoles={STAFF_ROLES}>
              <SlaPoliciesPage />
            </RoleGuard>
          }
        />
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export default App;
