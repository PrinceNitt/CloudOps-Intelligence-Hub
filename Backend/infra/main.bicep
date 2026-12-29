// =============================================================================
// CloudOps Intelligence Hub — Azure infrastructure (resource-group scope)
//
// Function App (Flex Consumption, .NET 10 isolated) → Azure SQL (Entra-only)
// All data-plane access uses one user-assigned managed identity. No SQL
// passwords, storage keys, or secrets are created by this template.
// =============================================================================

targetScope = 'resourceGroup'

@description('Deployment environment name, used in resource names and tags.')
@allowed([
  'staging'
  'production'
])
param environmentName string

@description('Azure region for all resources.')
param location string = resourceGroup().location

@description('Short workload prefix used in resource names.')
@maxLength(10)
param workloadName string = 'cloudops'

@description('Microsoft Entra tenant that issues API tokens and owns the SQL admin.')
param entraTenantId string = subscription().tenantId

@description('Application (client) ID of the CloudOps API app registration.')
param apiClientId string

@description('Accepted token audience. Defaults to api://<apiClientId>.')
param apiAudience string = ''

@description('Scopes or app roles accepted on business routes, comma separated (for example CloudOps.ReadWrite,CloudOps.ReadWrite.All). Required: Production startup fails without it.')
@minLength(1)
param apiRequiredScope string

@description('Optional scopes or app roles additionally required to approve RCA reports, comma separated.')
param apiApproverScope string = ''

@description('Optional extra token issuers, comma separated (for example the v1.0 issuer https://sts.windows.net/<tenant>/ when the app registration does not issue v2.0 tokens).')
param apiAdditionalValidIssuers string = ''

@description('Allow Azure-hosted callers through the SQL firewall. Access still requires an Entra principal in the database.')
param sqlAllowAzureServices bool = true

@description('Display name of the Entra principal (preferably a group) that administers Azure SQL.')
param sqlAdminLogin string

@description('Object ID of the Entra principal that administers Azure SQL.')
param sqlAdminObjectId string

@description('Type of the SQL admin principal.')
@allowed([
  'User'
  'Group'
  'Application'
])
param sqlAdminPrincipalType string = 'Group'

@description('Browser origins allowed to call the API. Leave empty when fronted by API Management.')
param corsAllowedOrigins array = []

@description('Maximum Flex Consumption instance count.')
@minValue(40)
@maxValue(1000)
param maximumInstanceCount int = 100

@description('Memory per Flex Consumption instance in MB.')
@allowed([
  512
  2048
  4096
])
param instanceMemoryMB int = 2048

@description('Serverless SQL max vCores.')
param sqlMaxVCores int = environmentName == 'production' ? 2 : 1

@description('Serverless SQL auto-pause delay in minutes. -1 disables auto-pause.')
param sqlAutoPauseDelayMinutes int = environmentName == 'production' ? -1 : 60

var suffix = uniqueString(subscription().id, resourceGroup().id, environmentName)
var baseName = '${workloadName}-${environmentName}'
var tags = {
  workload: workloadName
  environment: environmentName
}

var functionAppName = 'func-${baseName}-${suffix}'
var storageAccountName = take('st${workloadName}${take(environmentName, 4)}${suffix}', 24)
var deploymentContainerName = 'app-package-${take(suffix, 8)}'
var keyVaultName = take('kv-${workloadName}-${take(environmentName, 4)}-${suffix}', 24)
var sqlDatabaseName = 'sqldb-${workloadName}'

var roleIds = {
  storageBlobDataOwner: 'b7e6dc6d-f1e8-4753-8033-0f276bb0955b'
  keyVaultSecretsUser: '4633458b-17de-408a-b874-0445c86b69e6'
  monitoringMetricsPublisher: '3913510d-42f4-4e42-8a64-420c390055eb'
}

// -----------------------------------------------------------------------------
// Identity
// -----------------------------------------------------------------------------

resource appIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'id-${baseName}-${suffix}'
  location: location
  tags: tags
}

// -----------------------------------------------------------------------------
// Monitoring
// -----------------------------------------------------------------------------

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'log-${baseName}-${suffix}'
  location: location
  tags: tags
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: environmentName == 'production' ? 90 : 30
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-${baseName}-${suffix}'
  location: location
  tags: tags
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalytics.id
  }
}

// -----------------------------------------------------------------------------
// Storage (identity-only access, Flex Consumption deployment container)
// -----------------------------------------------------------------------------

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageAccountName
  location: location
  tags: tags
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
    allowCrossTenantReplication: false
    defaultToOAuthAuthentication: true
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
}

resource deploymentContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobService
  name: deploymentContainerName
  properties: {
    publicAccess: 'None'
  }
}

resource storageBlobOwner 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, appIdentity.id, roleIds.storageBlobDataOwner)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roleIds.storageBlobDataOwner)
    principalId: appIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource metricsPublisher 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: appInsights
  name: guid(appInsights.id, appIdentity.id, roleIds.monitoringMetricsPublisher)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roleIds.monitoringMetricsPublisher)
    principalId: appIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// -----------------------------------------------------------------------------
// Key Vault (RBAC) — holds future integration secrets; none are created here.
// -----------------------------------------------------------------------------

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  tags: tags
  properties: {
    tenantId: entraTenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 90
    enablePurgeProtection: environmentName == 'production' ? true : null
    publicNetworkAccess: 'Enabled'
  }
}

resource keyVaultAudit 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: keyVault
  name: 'audit-to-log-analytics'
  properties: {
    workspaceId: logAnalytics.id
    logs: [
      {
        categoryGroup: 'audit'
        enabled: true
      }
    ]
  }
}

resource keyVaultSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, appIdentity.id, roleIds.keyVaultSecretsUser)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', roleIds.keyVaultSecretsUser)
    principalId: appIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// -----------------------------------------------------------------------------
// Azure SQL (Entra-only authentication, serverless)
// -----------------------------------------------------------------------------

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: 'sql-${baseName}-${suffix}'
  location: location
  tags: tags
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      login: sqlAdminLogin
      sid: sqlAdminObjectId
      tenantId: entraTenantId
      principalType: sqlAdminPrincipalType
    }
  }
}

// Allows Azure-hosted callers (Function App, GitHub-hosted runners). Access
// still requires an Entra token for a principal that exists in the database.
resource sqlAllowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = if (sqlAllowAzureServices) {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource sqlDatabase 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: sqlDatabaseName
  location: location
  tags: tags
  sku: {
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: sqlMaxVCores
  }
  properties: {
    minCapacity: json('0.5')
    autoPauseDelay: sqlAutoPauseDelayMinutes
    zoneRedundant: false
    requestedBackupStorageRedundancy: environmentName == 'production' ? 'Geo' : 'Local'
  }
}

// Server-level auditing to Log Analytics (diagnostic setting lives on master).
resource sqlMaster 'Microsoft.Sql/servers/databases@2023-08-01-preview' existing = {
  parent: sqlServer
  name: 'master'
}

resource sqlAuditDiagnostics 'Microsoft.Insights/diagnosticSettings@2021-05-01-preview' = {
  scope: sqlMaster
  name: 'audit-to-log-analytics'
  properties: {
    workspaceId: logAnalytics.id
    logs: [
      {
        category: 'SQLSecurityAuditEvents'
        enabled: true
      }
    ]
  }
}

resource sqlAuditing 'Microsoft.Sql/servers/auditingSettings@2023-08-01-preview' = {
  parent: sqlServer
  name: 'default'
  properties: {
    state: 'Enabled'
    isAzureMonitorTargetEnabled: true
  }
  dependsOn: [
    sqlAuditDiagnostics
  ]
}

// -----------------------------------------------------------------------------
// Function App (Flex Consumption)
// -----------------------------------------------------------------------------

resource hostingPlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'plan-${baseName}-${suffix}'
  location: location
  tags: tags
  kind: 'functionapp'
  sku: {
    tier: 'FlexConsumption'
    name: 'FC1'
  }
  properties: {
    reserved: true
  }
}

var sqlConnectionString = 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${sqlDatabaseName};Authentication=Active Directory Managed Identity;User Id=${appIdentity.properties.clientId};Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: functionAppName
  location: location
  tags: tags
  kind: 'functionapp,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${appIdentity.id}': {}
    }
  }
  properties: {
    serverFarmId: hostingPlan.id
    httpsOnly: true
    keyVaultReferenceIdentity: appIdentity.id
    siteConfig: {
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      cors: {
        allowedOrigins: corsAllowedOrigins
        supportCredentials: false
      }
      appSettings: [
        {
          name: 'AzureWebJobsStorage__accountName'
          value: storage.name
        }
        {
          name: 'AzureWebJobsStorage__credential'
          value: 'managedidentity'
        }
        {
          name: 'AzureWebJobsStorage__clientId'
          value: appIdentity.properties.clientId
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsights.properties.ConnectionString
        }
        {
          name: 'APPLICATIONINSIGHTS_AUTHENTICATION_STRING'
          value: 'ClientId=${appIdentity.properties.clientId};Authorization=AAD'
        }
        {
          name: 'AZURE_CLIENT_ID'
          value: appIdentity.properties.clientId
        }
        {
          name: 'ConnectionStrings__CloudOpsDb'
          value: sqlConnectionString
        }
        {
          name: 'Database__CommandTimeoutSeconds'
          value: '30'
        }
        {
          name: 'Database__MaxRetryCount'
          value: '5'
        }
        {
          name: 'Database__MaxRetryDelaySeconds'
          value: '10'
        }
        {
          name: 'EntraId__Enabled'
          value: 'true'
        }
        {
          name: 'EntraId__Instance'
          value: environment().authentication.loginEndpoint
        }
        {
          name: 'EntraId__TenantId'
          value: entraTenantId
        }
        {
          name: 'EntraId__ClientId'
          value: apiClientId
        }
        {
          name: 'EntraId__Audience'
          value: empty(apiAudience) ? 'api://${apiClientId}' : apiAudience
        }
        {
          name: 'EntraId__RequiredScope'
          value: apiRequiredScope
        }
        {
          name: 'EntraId__ApproverScope'
          value: apiApproverScope
        }
        {
          name: 'EntraId__AdditionalValidIssuers'
          value: apiAdditionalValidIssuers
        }
        {
          name: 'KeyVault__Uri'
          value: keyVault.properties.vaultUri
        }
      ]
    }
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${storage.properties.primaryEndpoints.blob}${deploymentContainerName}'
          authentication: {
            type: 'UserAssignedIdentity'
            userAssignedIdentityResourceId: appIdentity.id
          }
        }
      }
      scaleAndConcurrency: {
        maximumInstanceCount: maximumInstanceCount
        instanceMemoryMB: instanceMemoryMB
      }
      runtime: {
        name: 'dotnet-isolated'
        version: '10.0'
      }
    }
  }
  dependsOn: [
    storageBlobOwner
    deploymentContainer
  ]
}

// Deployments use Entra-authenticated OneDeploy; disable FTP and SCM basic auth.
resource ftpBasicAuth 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = {
  parent: functionApp
  name: 'ftp'
  properties: {
    allow: false
  }
}

resource scmBasicAuth 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = {
  parent: functionApp
  name: 'scm'
  properties: {
    allow: false
  }
}

// -----------------------------------------------------------------------------
// Outputs (non-secret)
// -----------------------------------------------------------------------------

output functionAppName string = functionApp.name
output functionAppHostName string = functionApp.properties.defaultHostName
output appIdentityName string = appIdentity.name
output appIdentityClientId string = appIdentity.properties.clientId
output sqlServerName string = sqlServer.name
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output sqlDatabaseName string = sqlDatabase.name
output keyVaultName string = keyVault.name
output storageAccountName string = storage.name
