# CloudOps Intelligence Hub

AI-powered production root-cause analysis platform. One repository, two independent applications:

```
CloudOps-Intelligence-Hub/
├── Backend/            .NET 10 Clean Architecture API (Azure Functions) + infra (Bicep) + scripts
├── Frontend/           React 19 + TypeScript + Vite single-page app
├── .github/workflows/  backend-ci, backend-cd, frontend-ci, frontend-cd (path-filtered)
├── .gitignore
└── README.md
```
Backend and Frontend share no source code or dependencies. They talk only over HTTP. Each has its own configuration, pipelines, and deployment target.
---
## Backend
### Architecture
```
CloudOps.Domain           → no project dependencies
CloudOps.Application      → CloudOps.Domain
CloudOps.Infrastructure   → CloudOps.Application, CloudOps.Domain
CloudOps.Http             → CloudOps.Application, CloudOps.Infrastructure
CloudOps.Functions        → CloudOps.Application, CloudOps.Http, CloudOps.Infrastructure  (sole API host)
CloudOps.Tests            → Domain, Application, Infrastructure, Http, Functions
```
The .NET SDK is pinned to 10.0.404 in `Backend/global.json`.
Capabilities: Incident and Investigation lifecycles, Evidence, RCA generation and approval (heuristic analyzer), EF Core + Azure SQL, Microsoft Entra ID authentication (mandatory in Production), correlation IDs, RFC 7807 errors, health probes at `/health/live` and `/health/ready`.
### Prerequisites
- .NET SDK 10.0.404
- Azure Functions Core Tools v4 (`npm i -g azure-functions-core-tools@4`)
- Azurite (local storage emulator)
- SQL Server (local Docker) or Azure SQL (for database-backed endpoints)
### Setup and run
```bash
cd Backend
cp src/CloudOps.Functions/local.settings.json.example src/CloudOps.Functions/local.settings.json
# fill ConnectionStrings__CloudOpsDb (see Backend/.env.example); keep AZURE_FUNCTIONS_ENVIRONMENT=Development
dotnet restore CloudOps.slnx
dotnet build CloudOps.slnx --framework net10.0
dotnet test CloudOps.slnx --framework net10.0
ConnectionStrings__CloudOpsDb="<connection string>" ./scripts/migrate-db.sh   # apply migrations
func start --script-root src/CloudOps.Functions                               # http://localhost:7071
```
Configuration keys are documented in `Backend/.env.example`. Secrets, connection strings, and Entra IDs are never committed. In Azure, all settings are applied by `Backend/infra/main.bicep` and the app uses managed identity (no passwords).
If an iCloud-synced checkout breaks `bin/`/`obj/`, add `--artifacts-path /tmp/cloudops-artifacts -m:1`.
### Deployment
Release order (all through `backend-cd.yml`): infrastructure → migrations → API. See [Backend CD](#backend-cd).
---
## Frontend
React 19, TypeScript, Vite, Tailwind CSS v4, React Router 7, TanStack Query, MSAL (Microsoft Entra ID). Roadmap: `Frontend/docs/roadmap.md`.
### Prerequisites
- Node.js 20.19+ (CI uses 22)
### Setup and run
```bash
cd Frontend
npm install
cp .env.example .env     # VITE_API_BASE_URL=http://localhost:7071, VITE_AUTH_ENABLED=false for local
npm run dev              # http://localhost:5173
```
### Build and test
```bash
npm run typecheck
npm test
npm run build            # output: Frontend/dist
```
Configuration comes only from `VITE_*` variables (see `Frontend/.env.example`), validated at startup by `src/config.ts`. Production builds require `VITE_AUTH_ENABLED=true` and an https API URL. The SPA is a public client and holds no secrets.
### Connecting to the backend locally
1. Start the backend (`func start`, port 7071).
2. Set `VITE_API_BASE_URL=http://localhost:7071` in `Frontend/.env`.
3. The backend's local CORS (`local.settings.json` → `Host.CORS`) allows `http://localhost:5173`.
4. With `EntraId__Enabled=false` on the backend and `VITE_AUTH_ENABLED=false` on the frontend, no sign-in is needed locally.
---
## CI/CD
Workflows live in the repository-root `.github/workflows/` (GitHub only discovers workflows there) and are isolated with `paths` filters.
| Workflow | Triggers | Does |
|---|---|---|
| `backend-ci.yml` | push/PR touching `Backend/**` | restore, build, test with coverage, migration-script check |
| `backend-cd.yml` | push to `main` touching `Backend/src/**` → API to staging; manual dispatch for infra, migrations, API, production | runs Backend CI first, then the selected stages |
| `frontend-ci.yml` | push/PR touching `Frontend/**` | install, `npm audit`, lint (if configured), type check, tests, build |
| `frontend-cd.yml` | push to `main` touching `Frontend/**` → staging; manual dispatch for production | runs Frontend CI first, builds with environment variables, deploys to Azure Static Web Apps |

Frontend-only changes never run backend pipelines and vice versa. All Azure access uses GitHub OIDC; no long-lived cloud credentials are stored.

### Backend CD
GitHub environments: `staging`, `production` (enable required reviewers on `production`).
Variables: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP`, `AZURE_LOCATION`, `ENTRA_API_CLIENT_ID`, `ENTRA_API_REQUIRED_SCOPE`, `SQL_ADMIN_LOGIN`, `SQL_ADMIN_OBJECT_ID`, `SQL_ADMIN_PRINCIPAL_TYPE`; optional `ENTRA_API_AUDIENCE`, `ENTRA_API_APPROVER_SCOPE`, `ENTRA_API_ADDITIONAL_ISSUERS`, `CORS_ALLOWED_ORIGINS`, `SQL_ALLOW_AZURE_SERVICES`; after the first infra deployment `AZURE_FUNCTIONAPP_NAME`, `AZURE_SQL_SERVER_FQDN`, `AZURE_SQL_DATABASE`, `AZURE_APP_IDENTITY_NAME`.
### Frontend CD
GitHub environments: `frontend-staging`, `frontend-production` (enable required reviewers on `frontend-production`).
Variables: `FRONTEND_AZURE_CLIENT_ID` (OIDC identity with access to the Static Web App only), `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `FRONTEND_RESOURCE_GROUP`, `FRONTEND_STATIC_WEB_APP_NAME`, `FRONTEND_API_BASE_URL`, `FRONTEND_ENTRA_CLIENT_ID`, `FRONTEND_ENTRA_TENANT_ID`; optional `FRONTEND_ENTRA_INSTANCE`, `FRONTEND_ENTRA_REDIRECT_URI`, `FRONTEND_ENTRA_API_SCOPE` (set explicitly to `api://<ENTRA_API_CLIENT_ID>/<scope>` when SPA and API use separate Entra app registrations).
The Static Web Apps deployment token is fetched at deploy time through OIDC rather than stored as a secret. After the first frontend deployment, add its URL to the backend's `CORS_ALLOWED_ORIGINS` and to the Entra app registration's SPA redirect URIs.
