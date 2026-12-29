# Frontend Roadmap — CloudOps Intelligence Hub

Status: **Phase 0 + 1 implemented** in `frontend/` (scaffold, MSAL login, typed API client, Incidents workflow). Phases 2–4 pending.
Owner decision: React + TypeScript single-page app calling the existing Azure Functions API. No backend changes are required.

---

## 1. Goal

Give operators a web UI to run the full incident workflow already supported by the API:

```
Report Incident → Investigate → Add Evidence → Analyse → Generate RCA → Approve RCA → Mitigate / Resolve
```

The frontend is a **public client**: it never holds a secret. Identity comes from Microsoft Entra ID tokens (MSAL), and every value (API URL, tenant, client ID) is injected through environment variables at build/deploy time. Nothing is hardcoded.

## 2. Tech stack (decisions)

| Concern | Choice | Why |
|---|---|---|
| Framework | React 19 + TypeScript + Vite | Matches project architecture docs; fast dev server; typed API contracts |
| Auth | `@azure/msal-browser` + `@azure/msal-react` | Official Entra ID SPA support, silent token renewal, redirect flow |
| Routing | React Router | Standard nested layouts (list → detail) |
| Server state | TanStack Query | Caching, optimistic updates, retry on transient 5xx |
| HTTP | Axios with interceptors | Central token injection and ProblemDetails error mapping |
| Styling | Tailwind CSS | Utility-first, small bundle, consistent ops-dashboard look |
| Forms/validation | React Hook Form | Simple forms matching backend length limits (title ≤ 200 chars, etc.) |
| Tests | Vitest + Testing Library; Playwright later | Unit/component first, e2e when flows stabilise |
| Hosting | Azure Static Web Apps (Free tier) | Global CDN, HTTPS, GitHub OIDC deployment, SPA fallback routing |

Deliberately **not** in v1: Redux (TanStack Query covers server state), SSR/Next.js (no SEO need, adds hosting complexity), custom auth (never roll your own).

## 3. Folder structure (proposed)

```
frontend/
  public/
  src/
    main.tsx                  # app bootstrap, MSAL provider, QueryClient
    App.tsx                   # routes
    config.ts                 # reads VITE_* env vars, fails fast if missing
    auth/
      msalConfig.ts           # clientId, authority, redirectUri, scopes
      ProtectedRoute.tsx      # redirect to login when unauthenticated
    api/
      client.ts               # axios instance + token interceptor + error mapping
      incidents.ts
      investigations.ts
      evidence.ts
      rca.ts
      health.ts
    types/
      problemDetails.ts       # RFC 7807 error shape
      domain.ts               # Incident, Investigation, Evidence, RcaReport DTOs
    components/
      layout/                 # AppShell, Sidebar, Header, UserMenu
      common/                 # Pagination, StatusBadge, SeverityBadge, EmptyState, ConfirmDialog
      incidents/              # IncidentTable, IncidentForm, IncidentActions
      investigations/         # InvestigationTable, InvestigationForm, WorkflowActions
      evidence/               # EvidenceList, EvidenceForm
      rca/                    # RcaReportView, ApproveButton
    pages/
      LoginPage.tsx
      DashboardPage.tsx
      IncidentsPage.tsx
      IncidentDetailPage.tsx
      InvestigationsPage.tsx
      InvestigationDetailPage.tsx   # tabs: Overview | Evidence | RCA
      NotFoundPage.tsx
    hooks/
      useIncidents.ts
      useInvestigations.ts
      useEvidence.ts
      useRca.ts
    styles/
      index.css               # Tailwind directives
  .env.example                # documented variables, empty values
  vite.config.ts
  package.json
```

## 4. Configuration (all dynamic, no hardcoding)

Frontend `.env` (`.env.example` committed, real `.env` gitignored):

```bash
# API
VITE_API_BASE_URL=https://func-cloudops-staging-xxxx.azurewebsites.net

# Entra ID (public client — no secret ever)
VITE_ENTRA_CLIENT_ID=<api-app-client-id>
VITE_ENTRA_TENANT_ID=<tenant-id>
VITE_ENTRA_REDIRECT_URI=http://localhost:5173
```

Rules:

- `config.ts` validates these at startup and shows a clear error page if missing — never silently call a wrong URL.
- Scopes are derived: `api://${VITE_ENTRA_CLIENT_ID}/CloudOps.ReadWrite`.
- Approver actions use the backend when `EntraId:ApproverScope` is configured; the UI shows the Approve button only when the signed-in token carries it (backend still enforces — UI hiding is never the security control).

## 5. Authentication flow

1. User opens the app → `ProtectedRoute` checks MSAL account.
2. No account → redirect to Entra ID login (auth code + PKCE).
3. After login, the app calls `acquireTokenSilent` for the API scope before each request (axios interceptor).
4. Silent renew fails (expired refresh token) → interactive redirect to login.
5. Axios also handles `401` by attempting one silent renew + retry, then redirects to login. `403` shows a "you don't have access" page with the ProblemDetails `code`.

**One-time Entra setup (manual, per environment):**

- API app registration → **Authentication → Add a platform → Single-page application**:
  - `http://localhost:5173` (local)
  - `https://<your-static-web-app>.azurestaticapps.net` (production)
- **Expose an API:** scope `CloudOps.ReadWrite`; app role `CloudOps.ReadWrite.All` for service callers.
- Enterprise app → **Properties → Assignment required = Yes**, then assign users/groups. Unassigned users get no token — this is the first line of defence.

## 6. API mapping (existing backend — no changes needed)

| UI action | Endpoint | Notes |
|---|---|---|
| System status | `GET /health/live`, `GET /health/ready` | Anonymous; header indicator |
| List incidents | `GET /api/incidents?pageNumber=&pageSize=&status=` | pageSize ≤ 100 |
| Incident detail | `GET /api/incidents/{id}` | |
| Create incident | `POST /api/incidents` | Title ≤ 200 chars, severity enum |
| Mitigate / Resolve / Reopen | `POST /api/incidents/{id}/mitigate` \| `resolve` \| `reopen` | Confirm dialog for resolve |
| List/create investigations | `GET`/`POST /api/investigations` | Create requires a valid `relatedIncidentId` |
| Investigation workflow | `POST /api/investigations/{id}/start` \| `analyze` \| `resolve` \| `reopen` | Buttons enabled per current state |
| Evidence | `GET`/`POST /api/investigations/{id}/evidence` | Title ≤ 200, summary ≤ 4000 |
| Generate RCA | `POST /api/investigations/{id}/rca` | Heuristic analyzer in v1 |
| View RCA | `GET /api/investigations/{id}/rca` | Root cause, confidence, actions |
| Approve RCA | `POST /api/rca/{id}/approve` | Approver scope when configured |

Error contract: every failure is RFC 7807 `application/problem+json` with `code` and `traceId`. The axios layer converts these into a typed error and shows `detail` in a toast; `traceId` is displayed in a small "copy error details" affordance for support.

## 7. Pages in detail

1. **Login page** — appears only when redirected; "Sign in with Microsoft" button; handles MSAL redirect response and post-login return URL.
2. **Dashboard** — cards: open incidents by severity, investigations in progress, recent RCAs awaiting approval (derived from list endpoints; no new backend needed).
3. **Incidents** — server-paginated table (TanStack Query), status/severity filters, create dialog, row → detail route.
4. **Incident detail** — fields, status timeline, action buttons (Mitigate/Resolve/Reopen) with confirm dialogs; linked investigations list.
5. **Investigations** — table + create form (incident picker), detail page with workflow buttons based on state machine (`New → Collecting → Analyzing → Resolved`, reopen back to `Analyzing`).
6. **Evidence tab** — list + add-evidence form on the investigation detail page.
7. **RCA tab** — "Generate RCA" button, then report card (root cause, summary, confidence badge, recommended actions list), Approve button with confirmation. Already-approved state is read-only.

## 8. Local development

Prerequisites: Node 20+, backend running locally, **repo moved out of the iCloud-synced Desktop folder first** (iCloud file locks already break `dotnet build`; `node_modules` under iCloud sync is a known pain).

```bash
# Terminal 1 — backend (from repo root)
func start --script-root src/CloudOps.Functions   # http://localhost:7071

# Terminal 2 — frontend
cd frontend
npm install
cp .env.example .env        # fill VITE_* values
npm run dev                 # http://localhost:5173
```

- Local backend runs with `EntraId__Enabled=false` by default, so local UI testing needs no token. To test login locally, enable Entra on the backend (`local.settings.json`) and register the `localhost:5173` redirect URI (Section 5).
- CORS: `local.settings.json.example` already allows `http://localhost:5173,http://localhost:3000`. The API also sends `Cache-Control: no-store`, which browsers respect for API responses.

## 9. Deployment (Azure Static Web Apps)

1. Create Static Web App (Free) in the same resource group/region; build preset **React**, app location `frontend`, output `dist`.
2. GitHub workflow (OIDC, same identity pattern as existing workflows) builds with `VITE_*` values from GitHub environment variables and deploys.
3. Add the Static Web App URL to:
   - GitHub variable `CORS_ALLOWED_ORIGINS` → redeploy infra (`deploy-infra`), and
   - Entra app registration SPA redirect URIs.
4. Smoke test: load the site, sign in, create a test incident in staging.

A `staticwebapp.config.json` will set SPA navigation fallback (`/* → /index.html`) and baseline security headers (`X-Content-Type-Options: nosniff`, `Referrer-Policy`, restrictive `Content-Security-Policy`).

## 10. Security checklist for the frontend

- [ ] No secrets, client secrets, or connection strings in the frontend bundle (public client by design)
- [ ] All config via `VITE_*` env vars; `.env` gitignored, `.env.example` committed with empty values
- [ ] MSAL handles tokens in memory + session storage; never `localStorage` for tokens, never log tokens
- [ ] No `dangerouslySetInnerHTML` on user content (evidence summaries, RCA text) — React escapes by default
- [ ] Backend is the authority: UI hiding buttons is UX only; every rule (scope, approver, validation) is enforced server-side
- [ ] HTTPS everywhere in production; Static Web Apps enforces it
- [ ] Dependencies: run `npm audit` in CI; pin versions via lockfile

## 11. Delivery phases

| Phase | Scope | Acceptance |
|---|---|---|
| **0. Setup** | Move repo out of iCloud; scaffold Vite app; Tailwind; MSAL config; env template | `npm run dev` shows login redirect |
| **1. MVP** | Login, axios client + token interceptor, Incidents list/create/detail + actions | Operator can report and resolve an incident end-to-end locally |
| **2. Investigations** | Investigations CRUD + workflow buttons, Dashboard counts | Full investigation lifecycle from UI |
| **3. Evidence + RCA** | Evidence tab, RCA generate/view/approve | RCA approved from UI; approver-scope denial shows friendly 403 |
| **4. Harden & deploy** | Tests (Vitest), Static Web Apps + workflow, security headers | Staging URL live; anonymous API call still 401; smoke test passes |
| **5. Later** | API Management front door, charts/trends, notifications, dark mode | As per product priorities |

## 12. Risks / decisions to confirm before Phase 0

1. **Repo location:** move out of `~/Desktop` (iCloud) before any `npm install` — this is the existing build blocker for the backend too.
2. **UI library:** Tailwind (chosen) vs MUI/Ant Design if the team prefers ready-made components.
3. **Approver UX:** show Approve to everyone and let backend 403, or hide unless token has approver scope (needs frontend scope claim parsing — recommended).
4. **API Management:** docs show APIM in front of Functions later; frontend should only depend on `VITE_API_BASE_URL`, so swapping the URL later is a config change, not a code change.
