using CloudOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CloudOps.Infrastructure.Persistence;

/// <summary>
/// Design-time DbContext factory for EF Core tooling (migrations, scaffolding).
/// Used by the EF tools to instantiate <see cref="CloudOpsDbContext"/> outside of
/// the application's DI container. Only a design-time connection string is needed
/// because migration generation inspects the model and does not connect to a database.
/// </summary>
public class CloudOpsDbContextFactory : IDesignTimeDbContextFactory<CloudOpsDbContext>
{
    public CloudOpsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__CloudOpsDb")
            ?? throw new InvalidOperationException(
                "The 'ConnectionStrings__CloudOpsDb' environment variable must be set for design-time " +
                "DbContext creation. Set it via environment variables or user secrets before running EF Core tools.");

        var optionsBuilder = new DbContextOptionsBuilder<CloudOpsDbContext>();
        optionsBuilder.UseSqlServer(
            connectionString,
            sqlOptions => sqlOptions.CommandTimeout(30));

        return new CloudOpsDbContext(optionsBuilder.Options);
    }
}
