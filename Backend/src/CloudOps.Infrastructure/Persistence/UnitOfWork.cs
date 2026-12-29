using CloudOps.Application.Common;
using CloudOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CloudOps.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="IUnitOfWork"/>.
/// Coordinates persistence across all repositories sharing the same <see cref="CloudOpsDbContext"/>.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly CloudOpsDbContext _context;

    public UnitOfWork(CloudOpsDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
