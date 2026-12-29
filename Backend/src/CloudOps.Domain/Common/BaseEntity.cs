namespace CloudOps.Domain.Common;
/// <summary>
/// Base class for all entities. Provides a strongly typed identifier.
/// </summary>
public abstract class BaseEntity
{
    protected BaseEntity()
    {
        Id = Guid.NewGuid();
    }

    public Guid Id { get; protected set; }
}
