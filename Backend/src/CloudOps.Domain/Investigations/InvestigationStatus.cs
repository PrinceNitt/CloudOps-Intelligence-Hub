namespace CloudOps.Domain.Investigations;

using CloudOps.Domain.Common;

/// <summary>
/// Status value object for an Investigation aggregate root.
/// Valid lifecycle: New → Collecting → Analyzing → Resolved
/// Reopen: Resolved → Analyzing
/// </summary>
public sealed class InvestigationStatus : ValueObject
{
    public static readonly InvestigationStatus New = new("New");
    public static readonly InvestigationStatus Collecting = new("Collecting");
    public static readonly InvestigationStatus Analyzing = new("Analyzing");
    public static readonly InvestigationStatus Resolved = new("Resolved");

    private InvestigationStatus(string value) => Value = value;

    public string Value { get; init; }

    public static bool TryParse(string? value, out InvestigationStatus? status)
    {
        status = value switch
        {
            "New" => New,
            "Collecting" => Collecting,
            "Analyzing" => Analyzing,
            "Resolved" => Resolved,
            _ => null
        };

        return status is not null;
    }

    public static InvestigationStatus FromString(string value)
    {
        if (TryParse(value, out var status))
        {
            return status!;
        }

        throw new ArgumentException(
            "Investigation status must be New, Collecting, Analyzing, or Resolved.",
            nameof(value));
    }

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public static bool operator ==(InvestigationStatus? left, InvestigationStatus? right) =>
        EqualityComparer<InvestigationStatus>.Default.Equals(left, right);

    public static bool operator !=(InvestigationStatus? left, InvestigationStatus? right) =>
        !(left == right);

    public override bool Equals(object? obj)
    {
        if (obj is InvestigationStatus other)
        {
            return Value == other.Value;
        }
        return false;
    }

    public override int GetHashCode() => Value.GetHashCode();
}
