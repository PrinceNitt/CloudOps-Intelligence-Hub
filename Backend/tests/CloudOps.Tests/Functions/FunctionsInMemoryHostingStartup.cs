using CloudOps.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HostingStartup(typeof(CloudOps.Tests.Functions.FunctionsInMemoryHostingStartup))]

namespace CloudOps.Tests.Functions;

/// <summary>
/// Test-only hosting startup that swaps SQL Server for EF Core InMemory.
/// The Functions production host does not reference this assembly.
/// </summary>
public sealed class FunctionsInMemoryHostingStartup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder)
    {
        builder.ConfigureServices((context, services) =>
        {
            if (!context.Configuration.GetValue<bool>("Database:UseInMemory"))
            {
                return;
            }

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

            var databaseName = context.Configuration["Database:InMemoryDatabaseName"];
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                databaseName = "CloudOpsFunctionsInMemory";
            }

            services.AddDbContext<CloudOpsDbContext>(options =>
            {
                options.UseInMemoryDatabase(databaseName);
            });
        });
    }
}
