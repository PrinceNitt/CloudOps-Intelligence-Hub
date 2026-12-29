import { toApiError } from '../../api/errors';

export function ErrorBanner({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const apiError = toApiError(error);

  return (
    <div role="alert" className="rounded-md border border-red-200 bg-red-50 p-4 text-sm text-red-800">
      <p className="font-medium">{apiError.message}</p>
      {(apiError.code || apiError.traceId) && (
        <p className="mt-1 text-xs text-red-700">
          {apiError.code && <span>Code: {apiError.code}</span>}
          {apiError.code && apiError.traceId && <span> · </span>}
          {apiError.traceId && <span>Trace ID: {apiError.traceId}</span>}
        </p>
      )}
      {onRetry && (
        <button
          type="button"
          onClick={onRetry}
          className="mt-3 rounded-md bg-white px-3 py-1.5 text-xs font-medium text-red-800 ring-1 ring-red-300 hover:bg-red-100"
        >
          Try again
        </button>
      )}
    </div>
  );
}
