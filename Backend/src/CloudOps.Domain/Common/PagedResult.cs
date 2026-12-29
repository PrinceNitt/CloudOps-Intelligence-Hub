namespace CloudOps.Domain.Common;

/// <summary>
/// Result of a paginated query over a collection of entities.
/// </summary>
/// <typeparam name="T">The type of items in the page.</typeparam>
public record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount);
