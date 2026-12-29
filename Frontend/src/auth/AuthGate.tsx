import type { ReactNode } from 'react';
import { InteractionStatus } from '@azure/msal-browser';
import { useIsAuthenticated, useMsal } from '@azure/msal-react';
import { useAppServices } from '../app/AppContext';
import { SignInPage } from '../pages/SignInPage';

function Signing() {
  return (
    <main className="flex min-h-screen items-center justify-center bg-slate-50 p-8">
      <p className="text-sm text-slate-600">Signing you in with Microsoft…</p>
    </main>
  );
}

function AuthenticatedGate({ apiScope, children }: { apiScope: string; children: ReactNode }) {
  const isAuthenticated = useIsAuthenticated();
  const { inProgress } = useMsal();

  if (inProgress !== InteractionStatus.None && !isAuthenticated) {
    return <Signing />;
  }

  if (!isAuthenticated) {
    return <SignInPage apiScope={apiScope} />;
  }

  return <>{children}</>;
}

export function AuthGate({ children }: { children: ReactNode }) {
  const { config } = useAppServices();

  if (!config.auth) {
    return <>{children}</>;
  }

  return <AuthenticatedGate apiScope={config.auth.apiScope}>{children}</AuthenticatedGate>;
}
