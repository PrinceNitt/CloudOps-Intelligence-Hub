namespace CloudOps.Application.Common;

/// <summary>
/// Unit of work abstraction for coordinating persistence across repositories.
/// Application layer owns the interface; Infrastructure provides the implementation.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists all pending aggregate changes to the database.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The number of entities written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
