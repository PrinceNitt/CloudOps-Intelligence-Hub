import { BrowserRouter, Navigate, Route, Routes } from 'react-router';
import { AuthGate } from './auth/AuthGate';
import { ToastProvider } from './components/common/ToastProvider';
import { AppShell } from './components/layout/AppShell';
import { CloudConnectionPage } from './pages/CloudConnectionPage';
import { IncidentDetailPage } from './pages/IncidentDetailPage';
import { IncidentsPage } from './pages/IncidentsPage';
import { InvestigationDetailPage } from './pages/InvestigationDetailPage';
import { InvestigationsPage } from './pages/InvestigationsPage';
import { NotFoundPage } from './pages/StatusPages';

export function App() {
  return (
    <BrowserRouter>
      <ToastProvider>
        <AuthGate>
          <Routes>
            <Route element={<AppShell />}>
              <Route index element={<Navigate to="/incidents" replace />} />
              <Route path="incidents" element={<IncidentsPage />} />
              <Route path="incidents/:id" element={<IncidentDetailPage />} />
              <Route path="investigations" element={<InvestigationsPage />} />
              <Route path="investigations/:id" element={<InvestigationDetailPage />} />
              <Route path="cloud" element={<CloudConnectionPage />} />
              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Routes>
        </AuthGate>
      </ToastProvider>
    </BrowserRouter>
  );
}
