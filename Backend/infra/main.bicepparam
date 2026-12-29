using './main.bicep'

// Values come from the environment (GitHub environment variables in CI) so no
// tenant, client, or object IDs are committed.
param environmentName = readEnvironmentVariable('CLOUDOPS_ENVIRONMENT', 'staging')
param location = readEnvironmentVariable('AZURE_LOCATION', 'centralindia')
param entraTenantId = readEnvironmentVariable('ENTRA_TENANT_ID')
param apiClientId = readEnvironmentVariable('ENTRA_API_CLIENT_ID')
param apiAudience = readEnvironmentVariable('ENTRA_API_AUDIENCE', '')
param apiRequiredScope = readEnvironmentVariable('ENTRA_API_REQUIRED_SCOPE')
param apiApproverScope = readEnvironmentVariable('ENTRA_API_APPROVER_SCOPE', '')
param apiAdditionalValidIssuers = readEnvironmentVariable('ENTRA_API_ADDITIONAL_ISSUERS', '')
param sqlAllowAzureServices = bool(readEnvironmentVariable('SQL_ALLOW_AZURE_SERVICES', 'true'))
param sqlAdminLogin = readEnvironmentVariable('SQL_ADMIN_LOGIN')
param sqlAdminObjectId = readEnvironmentVariable('SQL_ADMIN_OBJECT_ID')
param sqlAdminPrincipalType = readEnvironmentVariable('SQL_ADMIN_PRINCIPAL_TYPE', 'Group')
param corsAllowedOrigins = empty(readEnvironmentVariable('CORS_ALLOWED_ORIGINS', ''))
  ? []
  : split(readEnvironmentVariable('CORS_ALLOWED_ORIGINS', ''), ',')
