import { useQuery } from '@tanstack/react-query';
import { useAppServices } from '../app/AppContext';
import { ErrorBanner } from '../components/common/ErrorBanner';
import { useToast } from '../components/common/ToastProvider';
import { formatDateTime } from '../utils/format';

export function CloudConnectionPage() {
  const { config, health } = useAppServices();
  const { notify } = useToast();

  const { data, error, isPending, isFetching, refetch } = useQuery({
    queryKey: ['cloud', 'health'],
    queryFn: () => health.check(),
  });

  const handleTest = async () => {
    const result = await refetch();
    if (result.isSuccess) {
      notify(`Cloud connected (${result.data.latencyMs} ms).`, 'success');
    }
  };

  return (
    <section className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold text-slate-900">Cloud Connection</h1>
          <p className="text-xs text-slate-500">
            Verify live connectivity to Azure Functions API, database readiness, and identity configuration.
          </p>
        </div>
        <button
          type="button"
          disabled={isFetching}
          onClick={() => void handleTest()}
          className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700 disabled:opacity-60"
        >
          {isFetching ? 'Testing…' : 'Test cloud connection'}
        </button>
      </div>

      {error && <ErrorBanner error={error} onRetry={() => void handleTest()} />}

      <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
        <div className="rounded-lg border border-slate-200 bg-white p-5">
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">API Endpoint</p>
          <p className="mt-2 break-all font-mono text-sm text-slate-900">{config.apiBaseUrl}</p>
          <p className="mt-2 text-xs text-slate-500">
            {data ? `Latency: ${data.latencyMs} ms` : isPending ? 'Checking…' : 'Unavailable'}
          </p>
        </div>

        <div className="rounded-lg border border-slate-200 bg-white p-5">
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">Service &amp; Database</p>
          <div className="mt-2 flex items-center gap-2">
            <span
              className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset ${
                data
                  ? 'bg-emerald-50 text-emerald-800 ring-emerald-200'
                  : 'bg-amber-50 text-amber-800 ring-amber-200'
              }`}
            >
              {data ? `${data.api.status} · DB ${data.readyText}` : isPending ? 'Checking…' : 'Disconnected'}
            </span>
          </div>
          {data && (
            <p className="mt-2 text-xs text-slate-500">
              {data.api.service} · {formatDateTime(data.api.timestamp)}
            </p>
          )}
        </div>

        <div className="rounded-lg border border-slate-200 bg-white p-5">
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">Identity Mode</p>
          <p className="mt-2 text-sm font-medium text-slate-900">
            {config.auth ? 'Microsoft Entra ID (SSO)' : 'Local Dev Mode (Auth disabled)'}
          </p>
          <p className="mt-2 truncate font-mono text-xs text-slate-500">
            {config.auth ? `Scope: ${config.auth.apiScope}` : 'Set VITE_AUTH_ENABLED=true for public SSO'}
          </p>
        </div>
      </div>
    </section>
  );
}
