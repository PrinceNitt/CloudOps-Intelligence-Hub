# CloudOps Intelligence Hub Constitution

## Core Principles

### I. Clean Architecture & Dependency Direction
The solution follows Clean Architecture principles while preserving the existing project-reference structure.
- `CloudOps.Domain` has no project dependencies.
- `CloudOps.Application` references `CloudOps.Domain`.
- `CloudOps.Infrastructure` references `CloudOps.Application` and `CloudOps.Domain`.
- `CloudOps.Http` references `CloudOps.Application` and `CloudOps.Infrastructure`.
- `CloudOps.Functions` references `CloudOps.Application`, `CloudOps.Http`, and `CloudOps.Infrastructure`.

New dependencies or changes to project references require architectural justification and review.

Business rules live in Application; Infrastructure and Http contain no business logic. Domain business failures return `Result`/`Result<T>`, never exceptions. Aggregates collect domain events and expose them read-only; events are raised but not dispatched. Strongly typed IDs (`IncidentId`, `InvestigationId`) wrap a `Guid` and reject `Guid.Empty`. Backend and Frontend share no source code or dependencies; they communicate only over HTTP.

### II. Domain Model Integrity
Time is injected through `TimeProvider`; `DateTime.UtcNow` is never called in domain code. Incident lifecycle: Open → Mitigated → Resolved → Open. Investigation lifecycle: New → Collecting → Analyzing → Resolved → Analyzing. Investigations reference an Incident by id and never mutate the Incident aggregate. An empty `RelatedIncidentId` is rejected; an unknown one is rejected as not found. Titles are required and limited to 200 characters. Severity is one of `Low`, `Medium`, `High`, `Critical`.

### III. Persistence & Reliability
`CloudOpsDbContext` maps Incidents, Investigations, EvidenceItems, and RcaReports to SQL Server via EF Core. `IUnitOfWork` is the persistence boundary; Application does not reference EF Core. Repositories, unit of work, and the readiness health check are registered even when the connection string is empty, so startup succeeds and database availability is reported by `/health/ready` and 503 responses. Migrations (`20261219120237_InitialCreate`, `20261224100000_AddEvidenceAndRca`) are applied as a deployment step via `Backend/scripts/migrate-db.sh`, never during Functions startup. Database unavailability returns 503 with code `Database.Unavailable`.

### IV. Security & Authentication
Microsoft Entra ID Bearer JWT authentication protects business routes when enabled, returning 401 (`Auth.Unauthorized`) or 403 (`Auth.Forbidden`) ProblemDetails while `/health/live`, `/health/ready`, and `/api/health` stay anonymous. Token validation is RS256 only, signed tokens and expiry required, issuer from the configured authority/OIDC metadata plus optional `EntraId:AdditionalValidIssuers` (no hardcoded hosts), 16 KB token limit, metadata refresh on signing-key rotation. `RequiredScope` and optional `ApproverScope` accept scopes separated by commas, semicolons, or spaces (`scp`), or app roles (`roles`). State-changing calls log caller `oid` and `azp`/`appid` for audit. In Production (`AZURE_FUNCTIONS_ENVIRONMENT` unset or `Production`), startup fails unless `EntraId:Enabled=true` with `TenantId`, `ClientId`, an https `Instance`, and a non-empty `RequiredScope`. Test hooks (`CLOUDOPS_FUNCTIONS_TEST_STARTUP`, `CLOUDOPS_TEST_UNHANDLED`) are ignored outside Development. Connection strings, Entra IDs, and Application Insights connection strings are never committed; SQL connects via managed identity (`Authentication=Active Directory Managed Identity`).

### V. Observability, Error Handling & Security Headers
Incident and Investigation services write structured logs for create, get, list, and state transitions, including identifiers, severity, paging totals, and error codes — never request titles or bodies. Every HTTP request accepts `X-Correlation-ID` when non-empty, at most 128 characters, and free of control characters; otherwise the host uses the request trace id. The same value is returned as `X-Correlation-ID` and used as the 500 `traceId`. Request completion logs include method, path, status code, duration, and correlation id; bodies, connection strings, and tokens are not logged. Global exception middleware returns RFC 7807 `problem+json`. Responses carry `X-Content-Type-Options: nosniff` globally and on Static Web Apps responses, while `Cache-Control: no-store` is configured on backend Functions responses; JSON bodies over 256 KB are rejected. Application Insights is enabled only when `APPLICATIONINSIGHTS_CONNECTION_STRING` is non-empty.

## Technology Stack & Delivery

Backend: .NET 10 (SDK pinned to 10.0.404 via `Backend/global.json`, `rollForward: latestPatch`), Azure Functions isolated worker with ASP.NET Core integration, empty `routePrefix` so routes stay `/api/incidents`, `/api/investigations`, `/api/investigations/{investigationId}/evidence`, `/api/investigations/{investigationId}/rca`, `/api/rca/{id}/approve`, `/health/live`, `/health/ready`. Infrastructure defined with Bicep (`main.bicep` + `main.bicepparam`): Flex Consumption Function App (.NET 10 isolated), user-assigned managed identity, identity-only storage, App Insights + Log Analytics, RBAC Key Vault, serverless Azure SQL with Entra-only auth. Frontend: React 19 + TypeScript + Vite, Tailwind v4, React Router 7, TanStack Query, MSAL; config comes only from `VITE_*` variables validated by `src/config.ts`. All Azure access uses GitHub OIDC. Release order inside `backend-cd.yml`: infra → migrations → API. GitHub only discovers workflows at the repository root; backend and frontend workflows are isolated with `paths` filters.

## Development Workflow & Quality Gates

Backend commands run from `Backend/`: `dotnet restore CloudOps.slnx`, `dotnet build CloudOps.slnx --framework net10.0`, `dotnet test CloudOps.slnx --framework net10.0`, `func start --script-root src/CloudOps.Functions`. If Desktop iCloud locking breaks the default build, add `--artifacts-path /tmp/cloudops-artifacts -m:1`. Frontend commands run from `Frontend/`: `npm install`, `npm run dev` (port 5173), `npm run typecheck`, `npm test`, `npm run build`. HTTP integration tests start a real `func` host. Local `func start` and HTTP integration tests run as Development. No connection strings, Entra IDs, or Application Insights connection strings are committed; `.env` files are gitignored with `.env.example` templates committed.

## Governance

This constitution supersedes all other project practices and is the authority for governance decisions in this repository. Amendments require documentation, approval, and a migration plan; changes are recorded with an incremented semantic version and a `LAST_AMENDED_DATE`. Versioning policy: MAJOR for backward-incompatible governance/principle removals or redefinitions, MINOR for new principles or materially expanded guidance, PATCH for clarifications, wording, or typo fixes. All PRs and reviews must verify compliance with these principles; complexity must be justified. `CLAUDE.md` holds runtime development guidance used alongside this constitution.

**Version**: 1.0.0 | **Ratified**: 2026-12-30 | **Last Amended**: 2026-12-30
