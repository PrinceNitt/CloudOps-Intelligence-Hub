import { createContext, useContext, type ReactNode } from 'react';
import type { AppConfig } from '../config';
import type { HealthApi } from '../api/health';
import type { IncidentsApi } from '../api/incidents';
import type { InvestigationsApi } from '../api/investigations';

export interface AppServices {
  config: AppConfig;
  health: HealthApi;
  incidents: IncidentsApi;
  investigations: InvestigationsApi;
}

const AppContext = createContext<AppServices | null>(null);

export function AppProvider({ services, children }: { services: AppServices; children: ReactNode }) {
  return <AppContext.Provider value={services}>{children}</AppContext.Provider>;
}

export function useAppServices(): AppServices {
  const services = useContext(AppContext);
  if (!services) {
    throw new Error('useAppServices must be used inside AppProvider.');
  }
  return services;
}
