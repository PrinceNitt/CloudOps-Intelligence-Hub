import { useEffect, useRef } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate } from 'react-router';
import { useCreateInvestigation } from '../../hooks/useInvestigations';
import { INVESTIGATION_TITLE_MAX_LENGTH } from '../../types/domain';
import { ErrorBanner } from '../common/ErrorBanner';
import { useToast } from '../common/ToastProvider';

interface FormValues {
  title: string;
  relatedIncidentId: string;
}

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function CreateInvestigationDialog({
  open,
  onClose,
  defaultIncidentId = '',
}: {
  open: boolean;
  onClose: () => void;
  defaultIncidentId?: string;
}) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const navigate = useNavigate();
  const { notify } = useToast();
  const create = useCreateInvestigation();
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<FormValues>({
    defaultValues: { title: '', relatedIncidentId: defaultIncidentId },
  });

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) {
      return;
    }
    if (open && !dialog.open) {
      reset({ title: '', relatedIncidentId: defaultIncidentId });
      dialog.showModal();
    } else if (!open && dialog.open) {
      dialog.close();
    }
  }, [open, defaultIncidentId, reset]);

  const close = () => {
    reset({ title: '', relatedIncidentId: defaultIncidentId });
    create.reset();
    onClose();
  };

  const onSubmit = handleSubmit((values) => {
    const trimmedIncidentId = values.relatedIncidentId.trim();
    create.mutate(
      {
        title: values.title.trim(),
        relatedIncidentId: trimmedIncidentId ? trimmedIncidentId : null,
      },
      {
        onSuccess: (investigation) => {
          notify('Investigation created.', 'success');
          close();
          void navigate(`/investigations/${investigation.id}`);
        },
      },
    );
  });

  return (
    <dialog
      ref={dialogRef}
      onClose={close}
      aria-labelledby="create-investigation-title"
      className="m-auto w-full max-w-lg rounded-lg p-0 shadow-xl backdrop:bg-slate-900/50"
    >
      <form onSubmit={onSubmit} noValidate className="space-y-4 p-6">
        <h2 id="create-investigation-title" className="text-lg font-semibold text-slate-900">
          Start investigation
        </h2>

        {create.error && <ErrorBanner error={create.error} />}

        <div>
          <label htmlFor="investigation-title" className="block text-sm font-medium text-slate-700">
            Title
          </label>
          <input
            id="investigation-title"
            type="text"
            autoComplete="off"
            placeholder="e.g. Elevated 5xx latency in West US checkout API"
            maxLength={INVESTIGATION_TITLE_MAX_LENGTH}
            aria-invalid={errors.title ? 'true' : 'false'}
            className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-slate-500 focus:outline-none"
            {...register('title', {
              validate: (value) => {
                const trimmed = value.trim();
                if (!trimmed) {
                  return 'Title is required.';
                }
                if (trimmed.length > INVESTIGATION_TITLE_MAX_LENGTH) {
                  return `Title must be ${INVESTIGATION_TITLE_MAX_LENGTH} characters or fewer.`;
                }
                return true;
              },
            })}
          />
          {errors.title && <p className="mt-1 text-xs text-red-700">{errors.title.message}</p>}
        </div>

        <div>
          <label htmlFor="investigation-incident-id" className="block text-sm font-medium text-slate-700">
            Related Incident ID <span className="font-normal text-slate-400">(optional)</span>
          </label>
          <input
            id="investigation-incident-id"
            type="text"
            autoComplete="off"
            placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx"
            aria-invalid={errors.relatedIncidentId ? 'true' : 'false'}
            className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 font-mono text-xs focus:border-slate-500 focus:outline-none"
            {...register('relatedIncidentId', {
              validate: (value) => {
                const trimmed = value.trim();
                if (trimmed && !GUID_PATTERN.test(trimmed)) {
                  return 'Enter a valid Incident GUID or leave blank.';
                }
                return true;
              },
            })}
          />
          {errors.relatedIncidentId && (
            <p className="mt-1 text-xs text-red-700">{errors.relatedIncidentId.message}</p>
          )}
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
            disabled={create.isPending}
            className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700 disabled:opacity-60"
          >
            {create.isPending ? 'Creating…' : 'Start investigation'}
          </button>
        </div>
      </form>
    </dialog>
  );
}
