namespace CloudOps.Domain.Incidents;

using CloudOps.Domain.Common;

/// <summary>
/// Status value object for an Incident aggregate root.
/// Valid lifecycle: Open → Mitigated → Resolved
/// Reopen: Resolved → Open
/// </summary>
public sealed class IncidentStatus : ValueObject
{
    public static readonly IncidentStatus Open = new("Open");
    public static readonly IncidentStatus Mitigated = new("Mitigated");
    public static readonly IncidentStatus Resolved = new("Resolved");

    private IncidentStatus(string value) => Value = value;

    public string Value { get; init; }

    public static bool TryParse(string? value, out IncidentStatus? status)
    {
        status = value switch
        {
            "Open" => Open,
            "Mitigated" => Mitigated,
            "Resolved" => Resolved,
            _ => null
        };

        return status is not null;
    }

    public static IncidentStatus FromString(string value)
    {
        if (TryParse(value, out var status))
        {
            return status!;
        }

        throw new ArgumentException(
            "Incident status must be Open, Mitigated, or Resolved.",
            nameof(value));
    }

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public static bool operator ==(IncidentStatus? left, IncidentStatus? right) =>
        EqualityComparer<IncidentStatus>.Default.Equals(left, right);

    public static bool operator !=(IncidentStatus? left, IncidentStatus? right) =>
        !(left == right);

    public override bool Equals(object? obj)
    {
        if (obj is IncidentStatus other)
        {
            return Value == other.Value;
        }
        return false;
    }

    public override int GetHashCode() => Value.GetHashCode();
}
