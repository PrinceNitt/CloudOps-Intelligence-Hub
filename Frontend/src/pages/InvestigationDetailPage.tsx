import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useParams } from 'react-router';
import {
  useApproveRca,
  useCollectEvidence,
  useGenerateRca,
  useInvestigation,
  useInvestigationEvidence,
  useInvestigationRca,
  useInvestigationTransition,
} from '../hooks/useInvestigations';
import {
  availableInvestigationActions,
  EVIDENCE_SOURCES,
  EVIDENCE_SUMMARY_MAX_LENGTH,
  EVIDENCE_TITLE_MAX_LENGTH,
  INVESTIGATION_STATUSES,
  type EvidenceSource,
  type InvestigationAction,
} from '../types/domain';
import {
  ConfidenceBadge,
  EvidenceSourceBadge,
  InvestigationStatusBadge,
} from '../components/common/Badges';
import { ConfirmDialog } from '../components/common/ConfirmDialog';
import { CopyButton } from '../components/common/CopyButton';
import { ErrorBanner } from '../components/common/ErrorBanner';
import { useToast } from '../components/common/ToastProvider';
import { WorkflowStepper } from '../components/common/WorkflowStepper';
import { formatDateTime } from '../utils/format';

const actionLabels: Record<InvestigationAction, string> = {
  start: 'Start collecting',
  analyze: 'Begin analysis',
  resolve: 'Resolve',
  reopen: 'Reopen',
};

const confirmPrompts: Partial<Record<InvestigationAction, { title: string; message: string }>> = {
  resolve: {
    title: 'Resolve investigation',
    message: 'Mark this investigation as resolved? Ensure evidence and RCA conclusions are complete.',
  },
  reopen: {
    title: 'Reopen investigation',
    message: 'Reopen this resolved investigation back into Analyzing state?',
  },
};

interface EvidenceFormValues {
  source: EvidenceSource;
  title: string;
  summary: string;
}

export function InvestigationDetailPage() {
  const { id = '' } = useParams();
  const { notify } = useToast();
  const { data: investigation, error, isPending, refetch } = useInvestigation(id);
  const {
    data: evidence = [],
    error: evidenceError,
    isPending: evidencePending,
  } = useInvestigationEvidence(id);
  const {
    data: rcaReports = [],
    error: rcaError,
    isPending: rcaPending,
  } = useInvestigationRca(id);

  const transition = useInvestigationTransition(id);
  const collectEvidence = useCollectEvidence(id);
  const generateRca = useGenerateRca(id);
  const approveRca = useApproveRca(id);

  const [pendingAction, setPendingAction] = useState<InvestigationAction | null>(null);
  const [pendingApproveRcaId, setPendingApproveRcaId] = useState<string | null>(null);
  const [showEvidenceForm, setShowEvidenceForm] = useState(false);

  const {
    register,
    handleSubmit,
    reset: resetEvidenceForm,
    formState: { errors: evidenceErrors },
  } = useForm<EvidenceFormValues>({
    defaultValues: { source: 'Logs', title: '', summary: '' },
  });

  const executeTransition = (action: InvestigationAction) => {
    transition.mutate(action, {
      onSuccess: () => {
        setPendingAction(null);
        notify(`Investigation updated (${actionLabels[action]}).`, 'success');
      },
    });
  };

  const handleActionClick = (action: InvestigationAction) => {
    if (confirmPrompts[action]) {
      setPendingAction(action);
      return;
    }
    executeTransition(action);
  };

  const onSubmitEvidence = handleSubmit((values) => {
    collectEvidence.mutate(
      {
        source: values.source,
        title: values.title.trim(),
        summary: values.summary.trim(),
      },
      {
        onSuccess: () => {
          resetEvidenceForm({ source: 'Logs', title: '', summary: '' });
          setShowEvidenceForm(false);
          notify('Evidence item collected.', 'success');
        },
      },
    );
  });

  const handleGenerateRca = () => {
    generateRca.mutate(undefined, {
      onSuccess: () => {
        notify('RCA report generated from collected evidence.', 'success');
      },
    });
  };

  const confirmApproveRca = () => {
    if (!pendingApproveRcaId) {
      return;
    }
    approveRca.mutate(pendingApproveRcaId, {
      onSuccess: () => {
        setPendingApproveRcaId(null);
        notify('RCA report approved.', 'success');
      },
    });
  };

  return (
    <section className="space-y-6">
      <Link to="/investigations" className="inline-block text-sm text-slate-600 hover:underline">
        ← Back to investigations
      </Link>

      {error && <ErrorBanner error={error} onRetry={() => void refetch()} />}
      {transition.error && <ErrorBanner error={transition.error} />}

      {isPending ? (
        <div className="space-y-3 rounded-lg border border-slate-200 bg-white p-6">
          <div className="h-5 w-1/2 animate-pulse rounded bg-slate-200" />
          <div className="h-4 w-1/3 animate-pulse rounded bg-slate-100" />
        </div>
      ) : investigation ? (
        <>
          <article className="space-y-5 rounded-lg border border-slate-200 bg-white p-6">
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div className="space-y-2">
                <h1 className="break-words text-xl font-semibold text-slate-900">{investigation.title}</h1>
                <div className="flex flex-wrap items-center gap-2">
                  <InvestigationStatusBadge status={investigation.status} />
                  {investigation.relatedIncidentId && (
                    <Link
                      to={`/incidents/${investigation.relatedIncidentId}`}
                      className="inline-flex items-center rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-700 hover:bg-slate-200"
                    >
                      Incident {investigation.relatedIncidentId.slice(0, 8)}… ↗
                    </Link>
                  )}
                </div>
              </div>
              <div className="flex flex-wrap gap-2">
                {availableInvestigationActions(investigation.status).map((action) => (
                  <button
                    key={action}
                    type="button"
                    disabled={transition.isPending}
                    onClick={() => handleActionClick(action)}
                    className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700 disabled:opacity-60"
                  >
                    {actionLabels[action]}
                  </button>
                ))}
              </div>
            </div>

            <WorkflowStepper steps={INVESTIGATION_STATUSES} currentStep={investigation.status} />

            <dl className="grid grid-cols-1 gap-4 border-t border-slate-100 pt-4 text-sm sm:grid-cols-3">
              <div>
                <dt className="text-slate-500">Created</dt>
                <dd className="font-medium text-slate-900">{formatDateTime(investigation.createdAt)}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Last updated</dt>
                <dd className="font-medium text-slate-900">{formatDateTime(investigation.updatedAt)}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Resolved</dt>
                <dd className="font-medium text-slate-900">
                  {investigation.resolvedAt ? formatDateTime(investigation.resolvedAt) : '—'}
                </dd>
              </div>
            </dl>

            <div className="flex flex-wrap items-center justify-between gap-2 border-t border-slate-100 pt-4 text-xs text-slate-500">
              <span>Investigation ID: {investigation.id}</span>
              <CopyButton value={investigation.id} />
            </div>
          </article>

          {/* Evidence Workbench */}
          <section className="space-y-4 rounded-lg border border-slate-200 bg-white p-6">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 className="text-base font-semibold text-slate-900">
                  Evidence ({evidence.length})
                </h2>
                <p className="text-xs text-slate-500">
                  Attach logs, metrics, traces, alerts, or deployment signals for RCA synthesis.
                </p>
              </div>
              <button
                type="button"
                onClick={() => setShowEvidenceForm((prev) => !prev)}
                className="rounded-md border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
              >
                {showEvidenceForm ? 'Hide form' : '+ Collect evidence'}
              </button>
            </div>

            {showEvidenceForm && (
              <form
                onSubmit={onSubmitEvidence}
                noValidate
                className="space-y-3 rounded-lg border border-slate-200 bg-slate-50 p-4"
              >
                {collectEvidence.error && <ErrorBanner error={collectEvidence.error} />}
                <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                  <div>
                    <label htmlFor="evidence-source" className="block text-xs font-medium text-slate-700">
                      Source
                    </label>
                    <select
                      id="evidence-source"
                      className="mt-1 block w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm"
                      {...register('source', { required: true })}
                    >
                      {EVIDENCE_SOURCES.map((source) => (
                        <option key={source} value={source}>
                          {source}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="sm:col-span-2">
                    <label htmlFor="evidence-title" className="block text-xs font-medium text-slate-700">
                      Title
                    </label>
                    <input
                      id="evidence-title"
                      type="text"
                      placeholder="e.g. SQL connection pool exhaustion spike"
                      maxLength={EVIDENCE_TITLE_MAX_LENGTH}
                      className="mt-1 block w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm"
                      {...register('title', {
                        validate: (v) => (v.trim() ? true : 'Evidence title is required.'),
                      })}
                    />
                    {evidenceErrors.title && (
                      <p className="mt-1 text-xs text-red-700">{evidenceErrors.title.message}</p>
                    )}
                  </div>
                </div>
                <div>
                  <label htmlFor="evidence-summary" className="block text-xs font-medium text-slate-700">
                    Summary
                  </label>
                  <textarea
                    id="evidence-summary"
                    rows={3}
                    placeholder="Key observations, timestamps, error rates, or deployment SHA…"
                    maxLength={EVIDENCE_SUMMARY_MAX_LENGTH}
                    className="mt-1 block w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm"
                    {...register('summary', {
                      validate: (v) => (v.trim() ? true : 'Evidence summary is required.'),
                    })}
                  />
                  {evidenceErrors.summary && (
                    <p className="mt-1 text-xs text-red-700">{evidenceErrors.summary.message}</p>
                  )}
                </div>
                <div className="flex justify-end gap-2">
                  <button
                    type="button"
                    onClick={() => {
                      resetEvidenceForm();
                      setShowEvidenceForm(false);
                    }}
                    className="rounded-md px-3 py-1.5 text-sm font-medium text-slate-700 ring-1 ring-slate-300 hover:bg-white"
                  >
                    Cancel
                  </button>
                  <button
                    type="submit"
                    disabled={collectEvidence.isPending}
                    className="rounded-md bg-slate-900 px-4 py-1.5 text-sm font-medium text-white hover:bg-slate-700 disabled:opacity-60"
                  >
                    {collectEvidence.isPending ? 'Saving…' : 'Save evidence'}
                  </button>
                </div>
              </form>
            )}

            {evidenceError && <ErrorBanner error={evidenceError} />}

            {evidencePending ? (
              <p className="text-sm text-slate-500">Loading evidence…</p>
            ) : evidence.length === 0 ? (
              <div className="rounded-md border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                No evidence collected yet. Add at least one item to generate an RCA report.
              </div>
            ) : (
              <ul className="divide-y divide-slate-100">
                {evidence.map((item) => (
                  <li key={item.id} className="space-y-1 py-3 first:pt-0 last:pb-0">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <div className="flex items-center gap-2">
                        <EvidenceSourceBadge source={item.source} />
                        <span className="text-sm font-medium text-slate-900">{item.title}</span>
                      </div>
                      <span className="text-xs text-slate-500">{formatDateTime(item.collectedAt)}</span>
                    </div>
                    <p className="text-sm text-slate-600">{item.summary}</p>
                  </li>
                ))}
              </ul>
            )}
          </section>

          {/* RCA Workbench */}
          <section className="space-y-4 rounded-lg border border-slate-200 bg-white p-6">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 className="text-base font-semibold text-slate-900">
                  Root Cause Analysis ({rcaReports.length})
                </h2>
                <p className="text-xs text-slate-500">
                  Synthesize root cause and recommended actions from collected evidence.
                </p>
              </div>
              <button
                type="button"
                disabled={generateRca.isPending || evidence.length === 0}
                onClick={handleGenerateRca}
                className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700 disabled:opacity-50"
                title={evidence.length === 0 ? 'Collect evidence before generating RCA' : 'Generate RCA report'}
              >
                {generateRca.isPending ? 'Generating…' : 'Generate RCA report'}
              </button>
            </div>

            {generateRca.error && <ErrorBanner error={generateRca.error} />}
            {approveRca.error && <ErrorBanner error={approveRca.error} />}
            {rcaError && <ErrorBanner error={rcaError} />}

            {rcaPending ? (
              <p className="text-sm text-slate-500">Loading RCA reports…</p>
            ) : rcaReports.length === 0 ? (
              <div className="rounded-md border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                No RCA report generated yet.
              </div>
            ) : (
              <div className="space-y-4">
                {rcaReports.map((report) => (
                  <div
                    key={report.id}
                    className="space-y-3 rounded-lg border border-slate-200 bg-slate-50 p-4"
                  >
                    <div className="flex flex-wrap items-start justify-between gap-3">
                      <div className="space-y-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <ConfidenceBadge confidence={report.confidence} />
                          {report.isApproved ? (
                            <span className="inline-flex items-center rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-medium text-emerald-800 ring-1 ring-inset ring-emerald-200">
                              ✓ Approved {report.approvedAt ? `· ${formatDateTime(report.approvedAt)}` : ''}
                            </span>
                          ) : (
                            <span className="inline-flex items-center rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-medium text-amber-800 ring-1 ring-inset ring-amber-200">
                              Pending approval
                            </span>
                          )}
                        </div>
                        <h3 className="text-sm font-semibold text-slate-900">{report.rootCause}</h3>
                      </div>

                      {!report.isApproved && (
                        <button
                          type="button"
                          disabled={approveRca.isPending}
                          onClick={() => setPendingApproveRcaId(report.id)}
                          className="rounded-md bg-emerald-700 px-3 py-1.5 text-xs font-medium text-white hover:bg-emerald-800 disabled:opacity-60"
                        >
                          Approve RCA
                        </button>
                      )}
                    </div>

                    <p className="text-sm text-slate-700">{report.summary}</p>

                    <div className="rounded-md border border-slate-200 bg-white p-3">
                      <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                        Recommended Actions
                      </p>
                      <p className="mt-1 whitespace-pre-line text-sm text-slate-800">
                        {report.recommendedActions}
                      </p>
                    </div>

                    <p className="text-xs text-slate-500">Generated {formatDateTime(report.generatedAt)}</p>
                  </div>
                ))}
              </div>
            )}
          </section>
        </>
      ) : null}

      <ConfirmDialog
        open={pendingAction !== null}
        title={pendingAction ? (confirmPrompts[pendingAction]?.title ?? 'Confirm action') : 'Confirm'}
        message={pendingAction ? (confirmPrompts[pendingAction]?.message ?? '') : ''}
        confirmLabel={pendingAction ? actionLabels[pendingAction] : 'Confirm'}
        isPending={transition.isPending}
        onConfirm={() => pendingAction && executeTransition(pendingAction)}
        onCancel={() => setPendingAction(null)}
      />

      <ConfirmDialog
        open={pendingApproveRcaId !== null}
        title="Approve RCA report"
        message="Approve this Root Cause Analysis report? Approved RCA reports become immutable records."
        confirmLabel="Approve RCA"
        isPending={approveRca.isPending}
        onConfirm={confirmApproveRca}
        onCancel={() => setPendingApproveRcaId(null)}
      />
    </section>
  );
}
