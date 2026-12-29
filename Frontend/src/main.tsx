import { StrictMode, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import { MsalProvider } from '@azure/msal-react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { App } from './App';
import { AppProvider } from './app/AppContext';
import { createApiClient } from './api/client';
import { ApiError } from './api/errors';
import { createHealthApi } from './api/health';
import { createIncidentsApi } from './api/incidents';
import { createInvestigationsApi } from './api/investigations';
import { createMsalInstance, createMsalTokenProvider } from './auth/msal';
import { loadConfig, type RawEnv } from './config';
import { ConfigErrorPage } from './pages/StatusPages';
import './styles/index.css';

function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 30_000,
        refetchOnWindowFocus: false,
        // Client errors (validation, auth, not found) will not succeed on retry.
        retry: (failureCount, error) =>
          failureCount < 2 && !(error instanceof ApiError && error.status >= 400 && error.status < 500),
      },
    },
  });
}

async function bootstrap() {
  const root = createRoot(document.getElementById('root')!);
  const result = loadConfig(import.meta.env as unknown as RawEnv, import.meta.env.PROD, window.location.origin);

  if (!result.ok) {
    root.render(<ConfigErrorPage errors={result.errors} />);
    return;
  }

  const { config } = result;
  const msal = config.auth ? await createMsalInstance(config.auth) : null;
  const tokenProvider = msal && config.auth ? createMsalTokenProvider(msal, config.auth.apiScope) : null;
  const apiClient = createApiClient(config.apiBaseUrl, tokenProvider);
  const services = {
    config,
    health: createHealthApi(apiClient),
    incidents: createIncidentsApi(apiClient),
    investigations: createInvestigationsApi(apiClient),
  };

  let tree: ReactNode = (
    <AppProvider services={services}>
      <QueryClientProvider client={createQueryClient()}>
        <App />
      </QueryClientProvider>
    </AppProvider>
  );

  if (msal) {
    tree = <MsalProvider instance={msal}>{tree}</MsalProvider>;
  }

  root.render(<StrictMode>{tree}</StrictMode>);
}

void bootstrap();
