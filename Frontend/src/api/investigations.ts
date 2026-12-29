import type { AxiosInstance } from 'axios';
import type {
  CollectEvidenceRequest,
  CreateInvestigationRequest,
  EvidenceItem,
  Investigation,
  InvestigationAction,
  InvestigationStatus,
  PagedResult,
  RcaReport,
} from '../types/domain';

export interface InvestigationListQuery {
  pageNumber: number;
  pageSize: number;
  status?: InvestigationStatus;
}

export function createInvestigationsApi(client: AxiosInstance) {
  return {
    async list(query: InvestigationListQuery): Promise<PagedResult<Investigation>> {
      const { data } = await client.get<PagedResult<Investigation>>('/api/investigations', { params: query });
      return data;
    },

    async get(id: string): Promise<Investigation> {
      const { data } = await client.get<Investigation>(`/api/investigations/${encodeURIComponent(id)}`);
      return data;
    },

    async create(request: CreateInvestigationRequest): Promise<Investigation> {
      const { data } = await client.post<Investigation>('/api/investigations', request);
      return data;
    },

    async transition(id: string, action: InvestigationAction): Promise<void> {
      await client.post(`/api/investigations/${encodeURIComponent(id)}/${action}`);
    },

    async listEvidence(investigationId: string): Promise<EvidenceItem[]> {
      const { data } = await client.get<EvidenceItem[]>(
        `/api/investigations/${encodeURIComponent(investigationId)}/evidence`,
      );
      return data;
    },

    async collectEvidence(investigationId: string, request: CollectEvidenceRequest): Promise<EvidenceItem> {
      const { data } = await client.post<EvidenceItem>(
        `/api/investigations/${encodeURIComponent(investigationId)}/evidence`,
        request,
      );
      return data;
    },

    async listRca(investigationId: string): Promise<RcaReport[]> {
      const { data } = await client.get<RcaReport[]>(
        `/api/investigations/${encodeURIComponent(investigationId)}/rca`,
      );
      return data;
    },

    async generateRca(investigationId: string): Promise<RcaReport> {
      const { data } = await client.post<RcaReport>(
        `/api/investigations/${encodeURIComponent(investigationId)}/rca`,
      );
      return data;
    },

    async approveRca(rcaId: string): Promise<void> {
      await client.post(`/api/rca/${encodeURIComponent(rcaId)}/approve`);
    },
  };
}

export type InvestigationsApi = ReturnType<typeof createInvestigationsApi>;
