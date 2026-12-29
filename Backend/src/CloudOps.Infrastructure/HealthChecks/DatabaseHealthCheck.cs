using CloudOps.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CloudOps.Infrastructure.HealthChecks;

/// <summary>
/// Health check that verifies SQL Server connectivity through the existing
/// <see cref="CloudOpsDbContext"/> without performing any data access.
/// </summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly CloudOpsDbContext _dbContext;

    public DatabaseHealthCheck(CloudOpsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // CanConnectAsync opens a lightweight connection to verify SQL Server reachability.
            // It does not read or write any application data.
            bool canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("SQL Server is reachable.")
                : HealthCheckResult.Unhealthy("SQL Server is not reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "SQL Server connectivity check failed.",
                ex);
        }
    }
}
