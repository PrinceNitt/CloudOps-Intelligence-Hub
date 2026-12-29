using CloudOps.Domain.Common;

namespace CloudOps.Domain.Incidents;

/// <summary>
/// Strongly typed identifier for an Incident aggregate root.
/// Wraps a Guid for EF Core compatibility while preventing primitive obsession.
/// </summary>
public sealed class IncidentId : ValueObject, IEquatable<IncidentId>
{
    public Guid Value { get; }

    public IncidentId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Incident ID cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public static IncidentId CreateNew() => new(Guid.NewGuid());

    public static IncidentId FromGuid(Guid value) => new(value);

    public static implicit operator Guid(IncidentId id) => id.Value;

    public bool Equals(IncidentId? other) =>
        ReferenceEquals(this, other) || (other is not null && Value.Equals(other.Value));

    public override bool Equals(object? obj) => Equals(obj as IncidentId);

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(IncidentId? left, IncidentId? right) =>
        EqualityComparer<IncidentId>.Default.Equals(left, right);

    public static bool operator !=(IncidentId? left, IncidentId? right) =>
        !(left == right);

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
