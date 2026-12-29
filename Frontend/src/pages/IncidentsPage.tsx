import { useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { useIncidentList } from '../hooks/useIncidents';
import { INCIDENT_STATUSES, type IncidentStatus } from '../types/domain';
import { SeverityBadge, StatusBadge } from '../components/common/Badges';
import { ErrorBanner } from '../components/common/ErrorBanner';
import { Pagination } from '../components/common/Pagination';
import { ReportIncidentDialog } from '../components/incidents/ReportIncidentDialog';
import { formatDateTime } from '../utils/format';

const PAGE_SIZE = 20;

function parseStatus(raw: string | null): IncidentStatus | undefined {
  return INCIDENT_STATUSES.find((status) => status === raw);
}

function parsePage(raw: string | null): number {
  const page = Number(raw);
  return Number.isInteger(page) && page > 0 ? page : 1;
}

export function IncidentsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [dialogOpen, setDialogOpen] = useState(false);
  const [search, setSearch] = useState('');
  const status = parseStatus(searchParams.get('status'));
  const pageNumber = parsePage(searchParams.get('page'));
  const { data, error, isPending, isFetching, refetch } = useIncidentList({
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

  const updateParams = (next: { status?: IncidentStatus; page?: number }) => {
    const params = new URLSearchParams();
    if (next.status) {
      params.set('status', next.status);
    }
    if (next.page && next.page > 1) {
      params.set('page', String(next.page));
    }
    setSearchParams(params);
  };

  const pageCounts = useMemo(() => {
    const items = data?.items ?? [];
    return {
      Open: items.filter((item) => item.status === 'Open').length,
      Mitigated: items.filter((item) => item.status === 'Mitigated').length,
      Resolved: items.filter((item) => item.status === 'Resolved').length,
    };
  }, [data?.items]);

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
        item.severity.toLowerCase().includes(term),
    );
  }, [data?.items, search]);

  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold text-slate-900">Incidents</h1>
          <p className="text-xs text-slate-500">Track active operational incidents, mitigate impact, and launch investigations.</p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => void refetch()}
            disabled={isFetching}
            className="rounded-md border border-slate-300 bg-white px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-60"
            title="Refresh incidents"
          >
            {isFetching ? 'Refreshing…' : '↻ Refresh'}
          </button>
          <button
            type="button"
            onClick={() => setDialogOpen(true)}
            className="rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700"
            title="Shortcut: N"
          >
            + Report incident
          </button>
        </div>
      </div>

      {data && (
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
          <button
            type="button"
            onClick={() => updateParams({ status: undefined })}
            className={`rounded-lg border p-3 text-left transition ${
              !status ? 'border-slate-900 bg-slate-900 text-white' : 'border-slate-200 bg-white hover:bg-slate-50'
            }`}
          >
            <p className={`text-xs font-medium ${!status ? 'text-slate-300' : 'text-slate-500'}`}>Total matching</p>
            <p className="mt-1 text-2xl font-semibold">{data.totalCount}</p>
          </button>
          {INCIDENT_STATUSES.map((value) => {
            const active = status === value;
            return (
              <button
                key={value}
                type="button"
                onClick={() => updateParams({ status: active ? undefined : value })}
                className={`rounded-lg border p-3 text-left transition ${
                  active ? 'border-slate-900 bg-slate-900 text-white' : 'border-slate-200 bg-white hover:bg-slate-50'
                }`}
              >
                <p className={`text-xs font-medium ${active ? 'text-slate-300' : 'text-slate-500'}`}>
                  {value} (page)
                </p>
                <p className="mt-1 text-2xl font-semibold">{pageCounts[value]}</p>
              </button>
            );
          })}
        </div>
      )}

      <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-slate-200 bg-white p-3">
        <div className="flex flex-wrap items-center gap-1.5" role="group" aria-label="Filter by status">
          <button
            type="button"
            onClick={() => updateParams({ status: undefined })}
            className={`rounded-full px-3 py-1 text-xs font-medium transition ${
              !status ? 'bg-slate-900 text-white' : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
            }`}
          >
            All statuses
          </button>
          {INCIDENT_STATUSES.map((value) => (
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
          <label htmlFor="incident-search" className="sr-only">
            Search incidents
          </label>
          <input
            id="incident-search"
            type="search"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Filter by title, severity, or ID…"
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
            ? 'No incidents match your current search filter.'
            : `No incidents${status ? ` with status ${status}` : ''} yet.`}
        </div>
      ) : data ? (
        <div className={`overflow-hidden rounded-lg border border-slate-200 bg-white transition ${isFetching ? 'opacity-75' : ''}`}>
          <table className="min-w-full divide-y divide-slate-200 text-sm">
            <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
              <tr>
                <th scope="col" className="px-4 py-3">Title</th>
                <th scope="col" className="px-4 py-3">Severity</th>
                <th scope="col" className="px-4 py-3">Status</th>
                <th scope="col" className="px-4 py-3">Reported</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {filteredItems.map((incident) => (
                <tr key={incident.id} className="transition hover:bg-slate-50">
                  <td className="px-4 py-3">
                    <Link to={`/incidents/${incident.id}`} className="font-medium text-slate-900 hover:underline">
                      {incident.title}
                    </Link>
                  </td>
                  <td className="px-4 py-3"><SeverityBadge severity={incident.severity} /></td>
                  <td className="px-4 py-3"><StatusBadge status={incident.status} /></td>
                  <td className="px-4 py-3 text-slate-600">{formatDateTime(incident.createdAt)}</td>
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

      <ReportIncidentDialog open={dialogOpen} onClose={() => setDialogOpen(false)} />
    </section>
  );
}
