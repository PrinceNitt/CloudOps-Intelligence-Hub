# CLAUDE.md

Guidance for working in CloudOps Intelligence Hub.

## Overview

CloudOps Intelligence Hub is a .NET 10 Clean Architecture backend for an AI-powered production root-cause analysis platform. The current slice covers Incident, Investigation, Evidence and RCA management for one organization, with optional Entra ID authentication. Azure Monitor/Service Bus integrations and the React frontend are later phases; RCA analysis is currently served by a heuristic analyzer.

```
CloudOps.Domain           → (no project dependencies)
CloudOps.Application      → CloudOps.Domain
CloudOps.Infrastructure   → CloudOps.Application, CloudOps.Domain
CloudOps.Http             → CloudOps.Application, CloudOps.Infrastructure
CloudOps.Functions        → CloudOps.Application, CloudOps.Http, CloudOps.Infrastructure
CloudOps.Tests            → Domain, Application, Infrastructure, Http, Functions
```

The .NET SDK is pinned to 10.0.404 via `Backend/global.json` (`rollForward: latestPatch`).

## Repository layout

- `Backend/` — .NET solution (`CloudOps.slnx`), `src/`, `tests/`, `infra/` (Bicep), `scripts/`, `.env.example`.
- `Frontend/` — React/Vite SPA (see Frontend section).
- `.github/workflows/` — `backend-ci.yml`, `backend-cd.yml`, `frontend-ci.yml`, `frontend-cd.yml`, isolated with `paths` filters. GitHub only discovers workflows at the repository root.
- Backend and Frontend share no code or dependencies.

## Commands

Backend commands run from `Backend/`:

```bash
dotnet restore CloudOps.slnx
dotnet build CloudOps.slnx --framework net10.0
dotnet test CloudOps.slnx --framework net10.0
dotnet test CloudOps.slnx --framework net10.0 --filter "FullyQualifiedName~IncidentTests"
func start --script-root src/CloudOps.Functions
```

If Desktop iCloud locking breaks the default build, add `--artifacts-path /tmp/cloudops-artifacts -m:1`.

## Architecture

**Domain**
- `Result` / `Result<T>` for business-rule failures.
- Strongly typed IDs (`IncidentId`, `InvestigationId`) wrap a `Guid`.
- `Incident`: Open → Mitigated → Resolved → Open.
- `Investigation`: New → Collecting → Analyzing → Resolved → Analyzing.
- Investigations reference an Incident by id. They do not mutate the Incident aggregate.
- An empty `RelatedIncidentId` is rejected. An unknown `RelatedIncidentId` is rejected as not found.
- Time is injected through `TimeProvider`.
- Titles are required and limited to 200 characters.
- Severity is `Low`, `Medium`, `High`, or `Critical`.

**Application**
- `IIncidentService`, `IInvestigationService`, `IEvidenceService`, and `IRcaService` implement the use cases (`IRcaAnalyzer` is backed by `HeuristicRcaAnalyzer`).
- `IUnitOfWork` is the persistence boundary. Application does not reference EF Core.
- `ICloudOpsService` remains a placeholder used by the Functions health stub.
- Incident and Investigation services write structured logs for create, get, list, and state transitions. Logs include identifiers, severity, paging totals, and error codes. They do not include request titles or bodies.

**Infrastructure**
- `CloudOpsDbContext` maps Incidents, Investigations, EvidenceItems and RcaReports to SQL Server.
- Repositories, unit of work, and the readiness health check are registered even when the connection string is empty. Startup succeeds; database availability is reported by `/health/ready` and by 503 responses.
- Migrations are applied as a deployment step via `Backend/scripts/migrate-db.sh` and the `migrations` job in `.github/workflows/backend-cd.yml`, not during Functions startup.
- Migrations: `20261219120237_InitialCreate`, `20261224100000_AddEvidenceAndRca`.

**Http**
- Shared Incident, Investigation, Evidence and RCA handlers, request parsing, ProblemDetails mapping, and database-unavailable handling.
- CloudOps.Functions calls these handlers. Business rules stay in Application.

**Functions**
- Sole business API host.
- Isolated worker with ASP.NET Core integration (`HttpRequest` / `IResult`).
- Empty HTTP `routePrefix`, so routes stay `/api/incidents`, `/api/investigations`, `/api/investigations/{investigationId}/evidence`, `/api/investigations/{investigationId}/rca`, `/api/rca/{id}/approve`, `/health/live`, and `/health/ready`.
- Incident and Investigation HTTP triggers reuse `CloudOps.Http` handlers.
- `/api/health` remains the Functions smoke endpoint.
- Global exception middleware returns RFC 7807 `problem+json`.
- Database unavailability returns 503 with code `Database.Unavailable`.
- HTTP integration tests start a real `func` host.
- Every HTTP request accepts `X-Correlation-ID` when the value is non-empty, at most 128 characters, and free of control characters. Otherwise the host uses the request trace id. The same value is returned as `X-Correlation-ID` and used as the 500 `traceId`.
- Request completion logs include method, path, status code, duration, and correlation id. Request bodies, connection strings, and tokens are not logged.
- Application Insights is enabled only when `APPLICATIONINSIGHTS_CONNECTION_STRING` is non-empty. Local runs and tests work without that setting.
- In Production (`AZURE_FUNCTIONS_ENVIRONMENT` unset or `Production`), startup fails unless `EntraId:Enabled=true` with `TenantId`, `ClientId`, an https `Instance`, and a non-empty `RequiredScope` (`EntraIdOptions.Validate`). Local `func start` and the HTTP integration tests run as Development.
- Token validation: RS256 only, signed tokens and expiry required, issuer from the configured authority/OIDC metadata plus optional `EntraId:AdditionalValidIssuers` (no hardcoded hosts), 16 KB token limit, metadata refresh on signing-key rotation.
- `RequiredScope` and optional `ApproverScope` (extra check on `ApproveRca`) accept comma-separated scopes (`scp`) or app roles (`roles`). State-changing calls log caller `oid` and `azp`/`appid` for audit.
- Test hooks (`CLOUDOPS_FUNCTIONS_TEST_STARTUP`, `CLOUDOPS_TEST_UNHANDLED`) are ignored outside Development.
- Responses carry `X-Content-Type-Options: nosniff` and `Cache-Control: no-store`; JSON bodies over 256 KB are rejected.
- Microsoft Entra ID Bearer JWT authentication and optional scope/role authorization (`EntraId:Enabled`, `TenantId`, `ClientId`, `Audience`, `RequiredScope`) protect business routes when enabled, returning 401 (`Auth.Unauthorized`) or 403 (`Auth.Forbidden`) ProblemDetails while keeping `/health/live`, `/health/ready`, and `/api/health` anonymous.

## Frontend (`Frontend/`)

- React 19 + TypeScript + Vite, Tailwind v4, React Router 7, TanStack Query, MSAL. Roadmap: `Frontend/docs/roadmap.md`.
- Commands (from `Frontend/`): `npm install`, `npm run dev` (port 5173), `npm run typecheck`, `npm test`, `npm run build`.
- Config comes only from `VITE_*` variables (`Frontend/.env.example`), validated by `src/config.ts`: production builds require `VITE_AUTH_ENABLED=true`; the API URL must be https except for localhost. Public client, no secrets.
- Axios client attaches the bearer token (not on health routes), sends `X-Correlation-ID`, retries once on 401 with a forced refresh, maps ProblemDetails to `ApiError`.
- `public/staticwebapp.config.json` provides SPA fallback and baseline security headers for Azure Static Web Apps.

## Infrastructure and delivery

- `Backend/infra/main.bicep` + `Backend/infra/main.bicepparam`: Flex Consumption Function App (.NET 10 isolated), user-assigned managed identity, identity-only storage, App Insights + Log Analytics, RBAC Key Vault, and serverless Azure SQL with Entra-only auth. Parameters are read from environment variables; no IDs or secrets are committed.
- The app connects to SQL with `Authentication=Active Directory Managed Identity`. The identity's database user is created by `Backend/scripts/grant-sql-access.sh` (go-sqlcmd, `ActiveDirectoryDefault`).
- Backend workflows: `backend-ci.yml` (restore, build, test with coverage, migration script check; `Backend/**` paths) and `backend-cd.yml` (push to main on `Backend/src/**` deploys the API to staging; manual dispatch selects infra what-if/deploy, migrations + identity grant, API deploy, and the environment). Smoke test checks `/health/live` and that anonymous business calls return 401.
- Frontend workflows: `frontend-ci.yml` (install, audit, lint if present, type check, test, build; `Frontend/**` paths) and `frontend-cd.yml` (Azure Static Web Apps, environments `frontend-staging`/`frontend-production`, `FRONTEND_*` variables, deployment token fetched via OIDC).
- All Azure access uses GitHub OIDC.
- GitHub environment variables (`staging`, `production`): `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP`, `AZURE_LOCATION`, `ENTRA_API_CLIENT_ID`, `ENTRA_API_REQUIRED_SCOPE`, optional `ENTRA_API_AUDIENCE`/`ENTRA_API_APPROVER_SCOPE`/`ENTRA_API_ADDITIONAL_ISSUERS`/`CORS_ALLOWED_ORIGINS`/`SQL_ALLOW_AZURE_SERVICES`, `SQL_ADMIN_LOGIN`, `SQL_ADMIN_OBJECT_ID`, `SQL_ADMIN_PRINCIPAL_TYPE`, and after the first infra deploy `AZURE_FUNCTIONAPP_NAME`, `AZURE_SQL_SERVER_FQDN`, `AZURE_SQL_DATABASE`, `AZURE_APP_IDENTITY_NAME` (from deployment outputs).
- Backend release order inside `backend-cd.yml`: infra → migrations → API.

## Conventions

- Dependencies flow Domain → Application → Infrastructure → Http → Functions.
- Domain business failures return `Result`, not exceptions.
- Aggregates collect domain events and expose them read-only. Domain events are raised and not dispatched.
- Strongly typed IDs reject `Guid.Empty`.
- Do not call `DateTime.UtcNow` in domain code.
- Do not commit connection strings, Entra IDs, or Application Insights connection strings.

## Current limitations

- One organization. Multi-organization support is deferred.
- Evidence is stored in SQL Server via EF Core and RCA reports are produced by `HeuristicRcaAnalyzer`; no Azure Monitor queries, Service Bus, AI model, or frontend yet.
- Application Insights telemetry is optional and is not provisioned by this repository.
- Domain events are raised and not dispatched.
- SQL Server connectivity is configured but not provisioned by this repository.
