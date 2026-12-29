import { useEffect, useRef } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate } from 'react-router';
import { useReportIncident } from '../../hooks/useIncidents';
import { INCIDENT_TITLE_MAX_LENGTH, SEVERITIES, type Severity } from '../../types/domain';
import { ErrorBanner } from '../common/ErrorBanner';
import { useToast } from '../common/ToastProvider';

interface FormValues {
  title: string;
  severity: Severity;
}

export function ReportIncidentDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const navigate = useNavigate();
  const { notify } = useToast();
  const report = useReportIncident();
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<FormValues>({ defaultValues: { title: '', severity: 'Medium' } });

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) {
      return;
    }
    if (open && !dialog.open) {
      dialog.showModal();
    } else if (!open && dialog.open) {
      dialog.close();
    }
  }, [open]);

  const close = () => {
    reset();
    report.reset();
    onClose();
  };

  const onSubmit = handleSubmit((values) => {
    report.mutate(
      { title: values.title.trim(), severity: values.severity },
      {
        onSuccess: (incident) => {
          notify('Incident reported.', 'success');
          close();
          void navigate(`/incidents/${incident.id}`);
        },
      },
    );
  });

  return (
    <dialog
      ref={dialogRef}
      onClose={close}
      aria-labelledby="report-incident-title"
      className="m-auto w-full max-w-lg rounded-lg p-0 shadow-xl backdrop:bg-slate-900/50"
    >
      <form onSubmit={onSubmit} noValidate className="space-y-4 p-6">
        <h2 id="report-incident-title" className="text-lg font-semibold">
          Report incident
        </h2>

        {report.error && <ErrorBanner error={report.error} />}

        <div>
          <label htmlFor="incident-title" className="block text-sm font-medium text-slate-700">
            Title
          </label>
          <input
            id="incident-title"
            type="text"
            autoComplete="off"
            maxLength={INCIDENT_TITLE_MAX_LENGTH}
            aria-invalid={errors.title ? 'true' : 'false'}
            className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
            {...register('title', {
              validate: (value) => {
                const trimmed = value.trim();
                if (!trimmed) {
                  return 'Title is required.';
                }
                if (trimmed.length > INCIDENT_TITLE_MAX_LENGTH) {
                  return `Title must be ${INCIDENT_TITLE_MAX_LENGTH} characters or fewer.`;
                }
                return true;
              },
            })}
          />
          {errors.title && <p className="mt-1 text-xs text-red-700">{errors.title.message}</p>}
        </div>

        <div>
          <label htmlFor="incident-severity" className="block text-sm font-medium text-slate-700">
            Severity
          </label>
          <select
            id="incident-severity"
            className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
            {...register('severity', { required: true })}
          >
            {SEVERITIES.map((severity) => (
              <option key={severity} value={severity}>
                {severity}
              </option>
            ))}
          </select>
        </div>

        <div className="flex justify-end gap-2 pt-2">
          <button
            type="button"
            onClick={close}
            className="rounded-md px-4 py-2 text-sm font-medium ring-1 ring-slate-300 hover:bg-slate-100"
          >
            Cancel
          </button>
          <button
            type="submit"
            disabled={report.isPending}
            className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700 disabled:opacity-60"
          >
            {report.isPending ? 'Reporting…' : 'Report incident'}
          </button>
        </div>
      </form>
    </dialog>
  );
}
