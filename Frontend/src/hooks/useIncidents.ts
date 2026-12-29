import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAppServices } from '../app/AppContext';
import type { IncidentListQuery } from '../api/incidents';
import type { ApiError } from '../api/errors';
import type { Incident, IncidentAction, ReportIncidentRequest } from '../types/domain';

export const incidentKeys = {
  all: ['incidents'] as const,
  list: (query: IncidentListQuery) => ['incidents', 'list', query] as const,
  detail: (id: string) => ['incidents', 'detail', id] as const,
};

export function useIncidentList(query: IncidentListQuery) {
  const { incidents } = useAppServices();
  return useQuery({
    queryKey: incidentKeys.list(query),
    queryFn: () => incidents.list(query),
    placeholderData: keepPreviousData,
  });
}

export function useIncident(id: string) {
  const { incidents } = useAppServices();
  return useQuery({
    queryKey: incidentKeys.detail(id),
    queryFn: () => incidents.get(id),
  });
}

export function useReportIncident() {
  const { incidents } = useAppServices();
  const queryClient = useQueryClient();
  return useMutation<Incident, ApiError, ReportIncidentRequest>({
    mutationFn: (request) => incidents.report(request),
    onSuccess: (incident) => {
      queryClient.setQueryData(incidentKeys.detail(incident.id), incident);
      void queryClient.invalidateQueries({ queryKey: incidentKeys.all });
    },
  });
}

export function useIncidentTransition(id: string) {
  const { incidents } = useAppServices();
  const queryClient = useQueryClient();
  return useMutation<void, ApiError, IncidentAction>({
    mutationFn: (action) => incidents.transition(id, action),
    onSettled: () => queryClient.invalidateQueries({ queryKey: incidentKeys.all }),
  });
}
