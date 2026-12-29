using CloudOps.Domain.Common;

namespace CloudOps.Domain.Rca;

public sealed class RcaReportId : ValueObject, IEquatable<RcaReportId>
{
    public Guid Value { get; }

    public RcaReportId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("RCA Report ID cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public static RcaReportId CreateNew() => new(Guid.NewGuid());
    public static RcaReportId FromGuid(Guid value) => new(value);
    public static implicit operator Guid(RcaReportId id) => id.Value;

    public bool Equals(RcaReportId? other) =>
        ReferenceEquals(this, other) || (other is not null && Value.Equals(other.Value));

    public override bool Equals(object? obj) => Equals(obj as RcaReportId);
    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(RcaReportId? left, RcaReportId? right) =>
        EqualityComparer<RcaReportId>.Default.Equals(left, right);

    public static bool operator !=(RcaReportId? left, RcaReportId? right) => !(left == right);

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
