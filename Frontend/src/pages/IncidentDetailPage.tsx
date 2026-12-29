import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { useIncident, useIncidentTransition } from '../hooks/useIncidents';
import { availableIncidentActions, INCIDENT_STATUSES, type IncidentAction } from '../types/domain';
import { SeverityBadge, StatusBadge } from '../components/common/Badges';
import { ConfirmDialog } from '../components/common/ConfirmDialog';
import { CopyButton } from '../components/common/CopyButton';
import { ErrorBanner } from '../components/common/ErrorBanner';
import { useToast } from '../components/common/ToastProvider';
import { WorkflowStepper } from '../components/common/WorkflowStepper';
import { CreateInvestigationDialog } from '../components/investigations/CreateInvestigationDialog';
import { formatDateTime } from '../utils/format';

const actionLabels: Record<IncidentAction, string> = {
  mitigate: 'Mark mitigated',
  resolve: 'Resolve',
  reopen: 'Reopen',
};

const confirmPrompts: Partial<Record<IncidentAction, { title: string; message: string }>> = {
  resolve: {
    title: 'Resolve incident',
    message: 'Resolve this incident? Make sure the root cause has been addressed.',
  },
  reopen: {
    title: 'Reopen incident',
    message: 'Reopen this resolved incident back to Open status?',
  },
};

export function IncidentDetailPage() {
  const { id = '' } = useParams();
  const { notify } = useToast();
  const { data: incident, error, isPending, refetch } = useIncident(id);
  const transition = useIncidentTransition(id);
  const [pendingAction, setPendingAction] = useState<IncidentAction | null>(null);
  const [investigationDialogOpen, setInvestigationDialogOpen] = useState(false);

  const executeTransition = (action: IncidentAction) => {
    transition.mutate(action, {
      onSuccess: () => {
        setPendingAction(null);
        notify(`Incident updated (${actionLabels[action]}).`, 'success');
      },
    });
  };

  const runAction = (action: IncidentAction) => {
    if (confirmPrompts[action]) {
      setPendingAction(action);
      return;
    }
    executeTransition(action);
  };

  return (
    <section className="space-y-4">
      <Link to="/incidents" className="inline-block text-sm text-slate-600 hover:underline">
        ← Back to incidents
      </Link>

      {error && <ErrorBanner error={error} onRetry={() => void refetch()} />}
      {transition.error && <ErrorBanner error={transition.error} />}

      {isPending ? (
        <div className="space-y-3 rounded-lg border border-slate-200 bg-white p-6">
          <div className="h-5 w-1/2 animate-pulse rounded bg-slate-200" />
          <div className="h-4 w-1/3 animate-pulse rounded bg-slate-100" />
        </div>
      ) : incident ? (
        <article className="space-y-5 rounded-lg border border-slate-200 bg-white p-6">
          <div className="flex flex-wrap items-start justify-between gap-4">
            <div className="space-y-2">
              <h1 className="break-words text-xl font-semibold text-slate-900">{incident.title}</h1>
              <div className="flex flex-wrap gap-2">
                <SeverityBadge severity={incident.severity} />
                <StatusBadge status={incident.status} />
              </div>
            </div>
            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                onClick={() => setInvestigationDialogOpen(true)}
                className="rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
              >
                + Start investigation
              </button>
              {availableIncidentActions(incident.status).map((action) => (
                <button
                  key={action}
                  type="button"
                  disabled={transition.isPending}
                  onClick={() => runAction(action)}
                  className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700 disabled:opacity-60"
                >
                  {actionLabels[action]}
                </button>
              ))}
            </div>
          </div>

          <WorkflowStepper steps={INCIDENT_STATUSES} currentStep={incident.status} />

          <dl className="grid grid-cols-1 gap-4 border-t border-slate-100 pt-4 text-sm sm:grid-cols-3">
            <div>
              <dt className="text-slate-500">Reported</dt>
              <dd className="font-medium text-slate-900">{formatDateTime(incident.createdAt)}</dd>
            </div>
            <div>
              <dt className="text-slate-500">Last updated</dt>
              <dd className="font-medium text-slate-900">{formatDateTime(incident.updatedAt)}</dd>
            </div>
            <div>
              <dt className="text-slate-500">Resolved</dt>
              <dd className="font-medium text-slate-900">
                {incident.resolvedAt ? formatDateTime(incident.resolvedAt) : '—'}
              </dd>
            </div>
          </dl>

          <div className="flex flex-wrap items-center justify-between gap-2 border-t border-slate-100 pt-4 text-xs text-slate-500">
            <span>Incident ID: {incident.id}</span>
            <CopyButton value={incident.id} />
          </div>
        </article>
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

      {incident && (
        <CreateInvestigationDialog
          open={investigationDialogOpen}
          onClose={() => setInvestigationDialogOpen(false)}
          defaultIncidentId={incident.id}
        />
      )}
    </section>
  );
}
