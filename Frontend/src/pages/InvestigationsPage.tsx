import { useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { useInvestigationList } from '../hooks/useInvestigations';
import { INVESTIGATION_STATUSES, type InvestigationStatus } from '../types/domain';
import { InvestigationStatusBadge } from '../components/common/Badges';
import { ErrorBanner } from '../components/common/ErrorBanner';
import { Pagination } from '../components/common/Pagination';
import { CreateInvestigationDialog } from '../components/investigations/CreateInvestigationDialog';
import { formatDateTime } from '../utils/format';

const PAGE_SIZE = 20;

function parseStatus(raw: string | null): InvestigationStatus | undefined {
  return INVESTIGATION_STATUSES.find((status) => status === raw);
}

function parsePage(raw: string | null): number {
  const page = Number(raw);
  return Number.isInteger(page) && page > 0 ? page : 1;
}

export function InvestigationsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [dialogOpen, setDialogOpen] = useState(false);
  const [search, setSearch] = useState('');
  const status = parseStatus(searchParams.get('status'));
  const pageNumber = parsePage(searchParams.get('page'));
  const { data, error, isPending, isFetching, refetch } = useInvestigationList({
    pageNumber,
    pageSize: PAGE_SIZE,
    status,
  });

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const target = event.target as HTMLElement | null;
      const isTyping = target?.tagName === 'INPUT' || target?.tagName === 'TEXTAREA' || target?.tagName === 'SELECT';
      if (!isTyping && event.key === 'n' && !event.metaKey && !event.ctrlKey && !dialogOpen) {
        event.preventDefault();
        setDialogOpen(true);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [dialogOpen]);

  const updateParams = (next: { status?: InvestigationStatus; page?: number }) => {
    const params = new URLSearchParams();
    if (next.status) {
      params.set('status', next.status);
    }
    if (next.page && next.page > 1) {
      params.set('page', String(next.page));
    }
    setSearchParams(params);
  };

  const filteredItems = useMemo(() => {
    const items = data?.items ?? [];
    const term = search.trim().toLowerCase();
    if (!term) {
      return items;
    }
    return items.filter(
      (item) =>
        item.title.toLowerCase().includes(term) ||
        item.id.toLowerCase().includes(term) ||
        (item.relatedIncidentId?.toLowerCase().includes(term) ?? false),
    );
  }, [data?.items, search]);

  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold text-slate-900">Investigations</h1>
          <p className="text-xs text-slate-500">Collect telemetry evidence, run RCA, and approve remediation.</p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => void refetch()}
            disabled={isFetching}
            className="rounded-md border border-slate-300 bg-white px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-60"
            title="Refresh investigations"
          >
            {isFetching ? 'Refreshing…' : '↻ Refresh'}
          </button>
          <button
            type="button"
            onClick={() => setDialogOpen(true)}
            className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700"
            title="Shortcut: N"
          >
            + New investigation
          </button>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-slate-200 bg-white p-3">
        <div className="flex flex-wrap items-center gap-1.5" role="group" aria-label="Filter by status">
          <button
            type="button"
            onClick={() => updateParams({ status: undefined })}
            className={`rounded-full px-3 py-1 text-xs font-medium transition ${
              !status ? 'bg-slate-900 text-white' : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
            }`}
          >
            All
          </button>
          {INVESTIGATION_STATUSES.map((value) => (
            <button
              key={value}
              type="button"
              onClick={() => updateParams({ status: value })}
              className={`rounded-full px-3 py-1 text-xs font-medium transition ${
                status === value ? 'bg-slate-900 text-white' : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
              }`}
            >
              {value}
            </button>
          ))}
        </div>

        <div className="relative w-full sm:w-64">
          <label htmlFor="investigation-search" className="sr-only">
            Search investigations
          </label>
          <input
            id="investigation-search"
            type="search"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Filter by title or ID…"
            className="w-full rounded-md border border-slate-300 px-3 py-1.5 text-sm focus:border-slate-500 focus:outline-none"
          />
        </div>
      </div>

      {error && <ErrorBanner error={error} onRetry={() => void refetch()} />}

      {isPending ? (
        <div className="space-y-2 rounded-lg border border-slate-200 bg-white p-6">
          <div className="h-4 w-1/3 animate-pulse rounded bg-slate-200" />
          <div className="h-4 w-2/3 animate-pulse rounded bg-slate-100" />
          <div className="h-4 w-1/2 animate-pulse rounded bg-slate-100" />
        </div>
      ) : data && filteredItems.length === 0 ? (
        <div className="rounded-lg border border-dashed border-slate-300 bg-white p-10 text-center text-sm text-slate-600">
          {search.trim()
            ? 'No investigations match your current search filter.'
            : `No investigations${status ? ` with status ${status}` : ''} yet.`}
        </div>
      ) : data ? (
        <div className={`overflow-hidden rounded-lg border border-slate-200 bg-white transition ${isFetching ? 'opacity-75' : ''}`}>
          <table className="min-w-full divide-y divide-slate-200 text-sm">
            <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
              <tr>
                <th scope="col" className="px-4 py-3">Title</th>
                <th scope="col" className="px-4 py-3">Status</th>
                <th scope="col" className="px-4 py-3">Incident</th>
                <th scope="col" className="px-4 py-3">Created</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {filteredItems.map((investigation) => (
                <tr key={investigation.id} className="transition hover:bg-slate-50">
                  <td className="px-4 py-3">
                    <Link
                      to={`/investigations/${investigation.id}`}
                      className="font-medium text-slate-900 hover:underline"
                    >
                      {investigation.title}
                    </Link>
                  </td>
                  <td className="px-4 py-3">
                    <InvestigationStatusBadge status={investigation.status} />
                  </td>
                  <td className="px-4 py-3 text-slate-600">
                    {investigation.relatedIncidentId ? (
                      <Link
                        to={`/incidents/${investigation.relatedIncidentId}`}
                        className="font-mono text-xs text-blue-700 hover:underline"
                      >
                        {investigation.relatedIncidentId.slice(0, 8)}…
                      </Link>
                    ) : (
                      <span className="text-slate-400">Standalone</span>
                    )}
                  </td>
                  <td className="px-4 py-3 text-slate-600">{formatDateTime(investigation.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <div className="border-t border-slate-200 px-4">
            <Pagination
              pageNumber={data.pageNumber}
              pageSize={data.pageSize}
              totalCount={data.totalCount}
              onPageChange={(page) => updateParams({ status, page })}
            />
          </div>
        </div>
      ) : null}

      <CreateInvestigationDialog open={dialogOpen} onClose={() => setDialogOpen(false)} />
    </section>
  );
}
