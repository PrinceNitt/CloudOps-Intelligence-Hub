import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAppServices } from '../app/AppContext';
import type { InvestigationListQuery } from '../api/investigations';
import type { ApiError } from '../api/errors';
import type {
  CollectEvidenceRequest,
  CreateInvestigationRequest,
  EvidenceItem,
  Investigation,
  InvestigationAction,
  RcaReport,
} from '../types/domain';

export const investigationKeys = {
  all: ['investigations'] as const,
  list: (query: InvestigationListQuery) => ['investigations', 'list', query] as const,
  detail: (id: string) => ['investigations', 'detail', id] as const,
  evidence: (id: string) => ['investigations', 'evidence', id] as const,
  rca: (id: string) => ['investigations', 'rca', id] as const,
};

export function useInvestigationList(query: InvestigationListQuery) {
  const { investigations } = useAppServices();
  return useQuery({
    queryKey: investigationKeys.list(query),
    queryFn: () => investigations.list(query),
    placeholderData: keepPreviousData,
  });
}

export function useInvestigation(id: string) {
  const { investigations } = useAppServices();
  return useQuery({
    queryKey: investigationKeys.detail(id),
    queryFn: () => investigations.get(id),
  });
}

export function useCreateInvestigation() {
  const { investigations } = useAppServices();
  const queryClient = useQueryClient();
  return useMutation<Investigation, ApiError, CreateInvestigationRequest>({
    mutationFn: (request) => investigations.create(request),
    onSuccess: (investigation) => {
      queryClient.setQueryData(investigationKeys.detail(investigation.id), investigation);
      void queryClient.invalidateQueries({ queryKey: investigationKeys.all });
    },
  });
}

export function useInvestigationTransition(id: string) {
  const { investigations } = useAppServices();
  const queryClient = useQueryClient();
  return useMutation<void, ApiError, InvestigationAction>({
    mutationFn: (action) => investigations.transition(id, action),
    onSettled: () => queryClient.invalidateQueries({ queryKey: investigationKeys.all }),
  });
}

export function useInvestigationEvidence(investigationId: string) {
  const { investigations } = useAppServices();
  return useQuery({
    queryKey: investigationKeys.evidence(investigationId),
    queryFn: () => investigations.listEvidence(investigationId),
  });
}

export function useCollectEvidence(investigationId: string) {
  const { investigations } = useAppServices();
  const queryClient = useQueryClient();
  return useMutation<EvidenceItem, ApiError, CollectEvidenceRequest>({
    mutationFn: (request) => investigations.collectEvidence(investigationId, request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: investigationKeys.evidence(investigationId) });
    },
  });
}

export function useInvestigationRca(investigationId: string) {
  const { investigations } = useAppServices();
  return useQuery({
    queryKey: investigationKeys.rca(investigationId),
    queryFn: () => investigations.listRca(investigationId),
  });
}

export function useGenerateRca(investigationId: string) {
  const { investigations } = useAppServices();
  const queryClient = useQueryClient();
  return useMutation<RcaReport, ApiError, void>({
    mutationFn: () => investigations.generateRca(investigationId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: investigationKeys.rca(investigationId) });
    },
  });
}

export function useApproveRca(investigationId: string) {
  const { investigations } = useAppServices();
  const queryClient = useQueryClient();
  return useMutation<void, ApiError, string>({
    mutationFn: (rcaId) => investigations.approveRca(rcaId),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: investigationKeys.rca(investigationId) });
    },
  });
}
