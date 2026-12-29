using CloudOps.Domain.Common;

namespace CloudOps.Domain.Rca;

public sealed class RcaConfidence : ValueObject
{
    public static readonly RcaConfidence Low = new("Low");
    public static readonly RcaConfidence Medium = new("Medium");
    public static readonly RcaConfidence High = new("High");

    private RcaConfidence(string value) => Value = value;

    public string Value { get; init; }

    public static bool TryParse(string? value, out RcaConfidence? confidence)
    {
        confidence = value?.Trim() switch
        {
            var v when string.Equals(v, "Low", StringComparison.OrdinalIgnoreCase) => Low,
            var v when string.Equals(v, "Medium", StringComparison.OrdinalIgnoreCase) => Medium,
            var v when string.Equals(v, "High", StringComparison.OrdinalIgnoreCase) => High,
            _ => null
        };
        return confidence is not null;
    }

    public static RcaConfidence FromString(string value)
    {
        if (TryParse(value, out var confidence))
        {
            return confidence!;
        }

        throw new ArgumentException($"Invalid RCA confidence '{value}'.", nameof(value));
    }

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
