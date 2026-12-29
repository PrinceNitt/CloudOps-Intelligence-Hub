# Deployment Plan — CloudOps Intelligence Hub

**Status:** Ready for Validation

## 1. Mode
MODIFY — existing .NET 10 Clean Architecture backend; add production infrastructure, CI/CD, and hardening. Frontend out of scope.

## 2. Requirements
- Classification: production business API (single organization).
- Auth: Microsoft Entra ID bearer JWT, mandatory in Production.
- Data: Azure SQL Database, Entra-only auth via Function App managed identity (no SQL passwords).
- Observability: Application Insights (workspace-based) + Log Analytics.

## 3. Components
| Component | Technology | Azure target |
|---|---|---|
| CloudOps.Functions (sole API host) | .NET 10 isolated worker, HTTP triggers | Azure Functions (Flex Consumption) |
| Persistence | EF Core 10 / SQL Server | Azure SQL Database (serverless) |
| Telemetry | App Insights worker SDK | Application Insights + Log Analytics |
| Secrets/config | App settings | Key Vault (RBAC) for any future secrets |
| Host storage | AzureWebJobsStorage | Storage account, identity-based access |

## 4. Recipe
Bicep (`infra/`) + GitHub Actions (OIDC `azure/login`). No azd.

## 5. Architecture decisions
- Function App uses a user-assigned managed identity for storage, deployment container, SQL, and Key Vault.
- SQL server: `azureADOnlyAuthentication: true`; no admin login/password anywhere.
- Connection string: `Authentication=Active Directory Managed Identity;User Id=<UAMI clientId>`.
- HTTPS only, TLS 1.2+, FTP disabled, storage shared-key access disabled, no public blob access.
- EF migrations stay a separate deployment step (`deploy-migrations.yml`).
- App startup fails in Production if Entra auth is disabled or misconfigured (fail-closed).

## 6. Execution checklist
- [x] Code hardening (fail-closed auth, host.json timeout, repo cleanup)
- [x] CI workflow (build + test on PR/push)
- [x] Deploy workflow (publish to Function App)
- [x] Bicep IaC (Function App, SQL, Key Vault, App Insights, storage, identity, RBAC)
- [ ] Build + tests green (local build blocked by iCloud file locks; CI verifies)
- [x] Docs updated

## 7. Manual steps after provisioning
- Grant the Function App identity a database user: `CREATE USER [<uami-name>] FROM EXTERNAL PROVIDER; ALTER ROLE db_datareader ADD MEMBER ...; ALTER ROLE db_datawriter ADD MEMBER ...;`
- Configure GitHub OIDC federated credential and environment secrets.
