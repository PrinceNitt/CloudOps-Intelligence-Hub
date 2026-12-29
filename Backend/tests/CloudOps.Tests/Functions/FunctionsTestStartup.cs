using CloudOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Test-only startup hook invoked by the Functions host when
/// CLOUDOPS_FUNCTIONS_TEST_STARTUP points at this assembly.
/// </summary>
public static class FunctionsTestStartup
{
    public static void Configure(IServiceCollection services, IConfiguration configuration)
    {
        var descriptors = services
            .Where(d =>
                d.ServiceType == typeof(CloudOpsDbContext) ||
                d.ServiceType == typeof(DbContextOptions<CloudOpsDbContext>) ||
                d.ServiceType == typeof(DbContextOptions) ||
                d.ServiceType == typeof(IDbContextOptionsConfiguration<CloudOpsDbContext>))
            .ToList();

        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }

        var databaseName = configuration["Database:InMemoryDatabaseName"];
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            databaseName = "CloudOpsFunctionsInMemory";
        }

        services.AddDbContext<CloudOpsDbContext>(options =>
        {
            options.UseInMemoryDatabase(databaseName);
        });
    }
}
