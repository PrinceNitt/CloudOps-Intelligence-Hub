using CloudOps.Domain.Common;

namespace CloudOps.Domain.Investigations;

/// <summary>
/// Strongly typed identifier for an Investigation aggregate root.
/// Wraps a Guid for EF Core compatibility while preventing primitive obsession.
/// </summary>
public sealed class InvestigationId : ValueObject, IEquatable<InvestigationId>
{
    public Guid Value { get; }

    public InvestigationId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Investigation ID cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public static InvestigationId CreateNew() => new(Guid.NewGuid());

    public static InvestigationId FromGuid(Guid value) => new(value);

    public static implicit operator Guid(InvestigationId id) => id.Value;

    public bool Equals(InvestigationId? other) =>
        ReferenceEquals(this, other) || (other is not null && Value.Equals(other.Value));

    public override bool Equals(object? obj) => Equals(obj as InvestigationId);

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(InvestigationId? left, InvestigationId? right) =>
        EqualityComparer<InvestigationId>.Default.Equals(left, right);

    public static bool operator !=(InvestigationId? left, InvestigationId? right) =>
        !(left == right);

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
