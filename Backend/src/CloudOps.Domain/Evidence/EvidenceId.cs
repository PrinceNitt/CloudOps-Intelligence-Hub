using CloudOps.Domain.Common;

namespace CloudOps.Domain.Evidence;

public sealed class EvidenceId : ValueObject, IEquatable<EvidenceId>
{
    public Guid Value { get; }

    public EvidenceId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Evidence ID cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public static EvidenceId CreateNew() => new(Guid.NewGuid());
    public static EvidenceId FromGuid(Guid value) => new(value);
    public static implicit operator Guid(EvidenceId id) => id.Value;

    public bool Equals(EvidenceId? other) =>
        ReferenceEquals(this, other) || (other is not null && Value.Equals(other.Value));

    public override bool Equals(object? obj) => Equals(obj as EvidenceId);
    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(EvidenceId? left, EvidenceId? right) =>
        EqualityComparer<EvidenceId>.Default.Equals(left, right);

    public static bool operator !=(EvidenceId? left, EvidenceId? right) => !(left == right);

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
