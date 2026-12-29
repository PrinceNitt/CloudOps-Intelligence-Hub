using CloudOps.Domain.Common;
using CloudOps.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace CloudOps.Infrastructure.Persistence.Repositories;

/// <summary>
/// Generic EF Core repository for aggregate roots.
/// </summary>
/// <typeparam name="T">The aggregate root type.</typeparam>
public class Repository<T> : IRepository<T> where T : class, IAggregateRoot
{
    protected readonly CloudOpsDbContext _context;

    public Repository(CloudOpsDbContext context)
    {
        _context = context;
    }

    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Set<T>().FirstOrDefaultAsync(BuildIdPredicate(id), cancellationToken);
    }

    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await _context.Set<T>().AddAsync(entity, cancellationToken);
    }

    public virtual async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Set<T>().AnyAsync(BuildIdPredicate(id), cancellationToken);
    }

    private static Expression<Func<T, bool>> BuildIdPredicate(Guid id)
    {
        // Compare the converted strongly typed key (IncidentId / InvestigationId)
        // rather than Id.Value. SQL Server cannot translate the Value member
        // access, while equality against FromGuid(id) uses the configured converter.
        var parameter = Expression.Parameter(typeof(T), "e");
        var idProperty = Expression.Property(parameter, "Id");
        var fromGuid = idProperty.Type.GetMethod("FromGuid", [typeof(Guid)])
            ?? throw new InvalidOperationException(
                $"{idProperty.Type.Name} must expose a static FromGuid(Guid) factory.");
        var typedId = Expression.Call(fromGuid, Expression.Constant(id, typeof(Guid)));
        var equality = Expression.Equal(idProperty, typedId);
        return Expression.Lambda<Func<T, bool>>(equality, parameter);
    }
}
