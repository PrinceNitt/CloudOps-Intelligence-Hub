export const SEVERITIES = ['Low', 'Medium', 'High', 'Critical'] as const;
export type Severity = (typeof SEVERITIES)[number];

export const INCIDENT_STATUSES = ['Open', 'Mitigated', 'Resolved'] as const;
export type IncidentStatus = (typeof INCIDENT_STATUSES)[number];

export const INVESTIGATION_STATUSES = ['New', 'Collecting', 'Analyzing', 'Resolved'] as const;
export type InvestigationStatus = (typeof INVESTIGATION_STATUSES)[number];

export const EVIDENCE_SOURCES = ['Logs', 'Metrics', 'Traces', 'Deployment', 'Alert', 'Manual'] as const;
export type EvidenceSource = (typeof EVIDENCE_SOURCES)[number];

export const RCA_CONFIDENCES = ['Low', 'Medium', 'High'] as const;
export type RcaConfidence = (typeof RCA_CONFIDENCES)[number];

export const INCIDENT_TITLE_MAX_LENGTH = 200;
export const INVESTIGATION_TITLE_MAX_LENGTH = 200;
export const EVIDENCE_TITLE_MAX_LENGTH = 200;
export const EVIDENCE_SUMMARY_MAX_LENGTH = 2000;
export const MAX_PAGE_SIZE = 100;

export interface Incident {
  id: string;
  title: string;
  status: IncidentStatus;
  severity: Severity;
  createdAt: string;
  updatedAt: string;
  resolvedAt: string | null;
}

export interface ReportIncidentRequest {
  title: string;
  severity: Severity;
}

export interface Investigation {
  id: string;
  relatedIncidentId: string | null;
  title: string;
  status: InvestigationStatus;
  createdAt: string;
  updatedAt: string;
  resolvedAt: string | null;
}

export interface CreateInvestigationRequest {
  title: string;
  relatedIncidentId?: string | null;
}

export interface EvidenceItem {
  id: string;
  investigationId: string;
  source: EvidenceSource;
  title: string;
  summary: string;
  collectedAt: string;
}

export interface CollectEvidenceRequest {
  source: EvidenceSource;
  title: string;
  summary: string;
}

export interface RcaReport {
  id: string;
  investigationId: string;
  rootCause: string;
  summary: string;
  confidence: RcaConfidence;
  recommendedActions: string;
  generatedAt: string;
  isApproved: boolean;
  approvedAt: string | null;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export type IncidentAction = 'mitigate' | 'resolve' | 'reopen';
export type InvestigationAction = 'start' | 'analyze' | 'resolve' | 'reopen';

// Mirrors the Incident aggregate: Open -> Mitigated -> Resolved -> Open.
const INCIDENT_TRANSITIONS: Record<IncidentStatus, IncidentAction[]> = {
  Open: ['mitigate'],
  Mitigated: ['resolve'],
  Resolved: ['reopen'],
};

// Mirrors the Investigation aggregate: New -> Collecting -> Analyzing -> Resolved -> Analyzing.
const INVESTIGATION_TRANSITIONS: Record<InvestigationStatus, InvestigationAction[]> = {
  New: ['start'],
  Collecting: ['analyze'],
  Analyzing: ['resolve'],
  Resolved: ['reopen'],
};

export function availableIncidentActions(status: IncidentStatus): IncidentAction[] {
  return INCIDENT_TRANSITIONS[status] ?? [];
}

export function availableInvestigationActions(status: InvestigationStatus): InvestigationAction[] {
  return INVESTIGATION_TRANSITIONS[status] ?? [];
}
