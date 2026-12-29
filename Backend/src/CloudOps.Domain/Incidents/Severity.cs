namespace CloudOps.Domain.Incidents;

using CloudOps.Domain.Common;

/// <summary>
/// Severity value object for an Incident.
/// Allowed values: Low, Medium, High, Critical.
/// </summary>
public sealed class Severity : ValueObject
{
    public static readonly Severity Low = new("Low");
    public static readonly Severity Medium = new("Medium");
    public static readonly Severity High = new("High");
    public static readonly Severity Critical = new("Critical");

    private Severity(string value)
    {
        Value = value;
    }

    public string Value { get; init; }

    public static bool TryParse(string? value, out Severity? severity)
    {
        severity = value switch
        {
            "Low" => Low,
            "Medium" => Medium,
            "High" => High,
            "Critical" => Critical,
            _ => null
        };

        return severity is not null;
    }

    public static Severity FromString(string value)
    {
        if (TryParse(value, out var severity))
        {
            return severity!;
        }

        throw new ArgumentException(
            "Severity must be Low, Medium, High, or Critical.",
            nameof(value));
    }

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public static bool operator ==(Severity? left, Severity? right) =>
        EqualityComparer<Severity>.Default.Equals(left, right);

    public static bool operator !=(Severity? left, Severity? right) =>
        !(left == right);

    public override bool Equals(object? obj)
    {
        if (obj is Severity other)
        {
            return Value == other.Value;
        }
        return false;
    }

    public override int GetHashCode() => Value.GetHashCode();
}
