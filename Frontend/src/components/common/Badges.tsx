import type {
  EvidenceSource,
  IncidentStatus,
  InvestigationStatus,
  RcaConfidence,
  Severity,
} from '../../types/domain';

const severityStyles: Record<Severity, string> = {
  Low: 'bg-slate-100 text-slate-700 ring-slate-300',
  Medium: 'bg-amber-50 text-amber-800 ring-amber-300',
  High: 'bg-orange-50 text-orange-800 ring-orange-300',
  Critical: 'bg-red-50 text-red-800 ring-red-300',
};

const statusStyles: Record<IncidentStatus, string> = {
  Open: 'bg-red-50 text-red-700 ring-red-200',
  Mitigated: 'bg-blue-50 text-blue-700 ring-blue-200',
  Resolved: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
};

const investigationStatusStyles: Record<InvestigationStatus, string> = {
  New: 'bg-slate-100 text-slate-700 ring-slate-300',
  Collecting: 'bg-amber-50 text-amber-800 ring-amber-300',
  Analyzing: 'bg-blue-50 text-blue-700 ring-blue-200',
  Resolved: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
};

const evidenceSourceStyles: Record<EvidenceSource, string> = {
  Logs: 'bg-slate-100 text-slate-700 ring-slate-300',
  Metrics: 'bg-indigo-50 text-indigo-700 ring-indigo-200',
  Traces: 'bg-purple-50 text-purple-700 ring-purple-200',
  Deployment: 'bg-amber-50 text-amber-800 ring-amber-300',
  Alert: 'bg-red-50 text-red-700 ring-red-200',
  Manual: 'bg-teal-50 text-teal-700 ring-teal-200',
};

const confidenceStyles: Record<RcaConfidence, string> = {
  Low: 'bg-slate-100 text-slate-700 ring-slate-300',
  Medium: 'bg-amber-50 text-amber-800 ring-amber-300',
  High: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
};

const base = 'inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset';

export function SeverityBadge({ severity }: { severity: Severity }) {
  return <span className={`${base} ${severityStyles[severity] ?? severityStyles.Low}`}>{severity}</span>;
}

export function StatusBadge({ status }: { status: IncidentStatus }) {
  return <span className={`${base} ${statusStyles[status] ?? statusStyles.Open}`}>{status}</span>;
}

export function InvestigationStatusBadge({ status }: { status: InvestigationStatus }) {
  return (
    <span className={`${base} ${investigationStatusStyles[status] ?? investigationStatusStyles.New}`}>
      {status}
    </span>
  );
}

export function EvidenceSourceBadge({ source }: { source: EvidenceSource }) {
  return (
    <span className={`${base} ${evidenceSourceStyles[source] ?? evidenceSourceStyles.Manual}`}>
      {source}
    </span>
  );
}

export function ConfidenceBadge({ confidence }: { confidence: RcaConfidence }) {
  return (
    <span className={`${base} ${confidenceStyles[confidence] ?? confidenceStyles.Low}`}>
      {confidence} confidence
    </span>
  );
}
