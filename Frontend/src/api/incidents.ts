import type { AxiosInstance } from 'axios';
import type {
  Incident,
  IncidentAction,
  IncidentStatus,
  PagedResult,
  ReportIncidentRequest,
} from '../types/domain';

export interface IncidentListQuery {
  pageNumber: number;
  pageSize: number;
  status?: IncidentStatus;
}

export function createIncidentsApi(client: AxiosInstance) {
  return {
    async list(query: IncidentListQuery): Promise<PagedResult<Incident>> {
      const { data } = await client.get<PagedResult<Incident>>('/api/incidents', { params: query });
      return data;
    },

    async get(id: string): Promise<Incident> {
      const { data } = await client.get<Incident>(`/api/incidents/${encodeURIComponent(id)}`);
      return data;
    },

    async report(request: ReportIncidentRequest): Promise<Incident> {
      const { data } = await client.post<Incident>('/api/incidents', request);
      return data;
    },

    async transition(id: string, action: IncidentAction): Promise<void> {
      await client.post(`/api/incidents/${encodeURIComponent(id)}/${action}`);
    },
  };
}

export type IncidentsApi = ReturnType<typeof createIncidentsApi>;
