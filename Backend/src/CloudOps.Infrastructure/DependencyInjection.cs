using CloudOps.Application.Common;
using CloudOps.Domain.Interfaces;
using CloudOps.Infrastructure.HealthChecks;
using CloudOps.Infrastructure.Persistence;
using CloudOps.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CloudOps.Infrastructure;

/// <summary>
/// Infrastructure layer DI extensions.
///
/// The DbContext, repositories, unit of work and health check are registered
/// unconditionally. The API must start when no connection string is configured;
/// database availability is then reported when requests and the readiness check
/// run (readiness Unhealthy, database-dependent endpoints 503) rather than by
/// failing startup.
///
/// Migrations are intentionally NOT applied here. Run them as a separate
/// deployment step (see README) before the new API version receives traffic.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers EF Core + SQL Server infrastructure services.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CloudOpsDb")
            ?? configuration["Database:ConnectionString"] ?? string.Empty;

        // Register the DbContext with the SQL Server provider even when the
        // connection string is empty or the server is unreachable. Both the
        // health check and the repositories need the DbContext to exist;
        // connectivity is verified when a request or the readiness check runs.
        services.AddDbContext<CloudOpsDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                var commandTimeout = configuration.GetValue<int?>(
                    "Database:CommandTimeoutSeconds") ?? 30;
                sqlOptions.CommandTimeout(commandTimeout);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: configuration.GetValue<int?>(
                        "Database:MaxRetryCount") ?? 3,
                    maxRetryDelay: TimeSpan.FromSeconds(
                        configuration.GetValue<int?>(
                            "Database:MaxRetryDelaySeconds") ?? 5),
                    errorNumbersToAdd: null);
            });
        });

        // Readiness is registered unconditionally so /health/ready reports
        // Unhealthy when the database is missing or unreachable instead of the
        // API failing to start.
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>(
                "sql_server",
                tags: new[] { "ready" },
                failureStatus: HealthStatus.Unhealthy);

        // Repositories and the unit of work are registered unconditionally so
        // Application services resolve even without a configured connection string.
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IIncidentRepository, IncidentRepository>();
        services.AddScoped<IInvestigationRepository, InvestigationRepository>();
        services.AddScoped<IEvidenceRepository, EvidenceRepository>();
        services.AddScoped<IRcaReportRepository, RcaReportRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
