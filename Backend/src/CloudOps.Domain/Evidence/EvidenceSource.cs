using CloudOps.Domain.Common;

namespace CloudOps.Domain.Evidence;

public sealed class EvidenceSource : ValueObject
{
    public static readonly EvidenceSource Logs = new("Logs");
    public static readonly EvidenceSource Metrics = new("Metrics");
    public static readonly EvidenceSource Traces = new("Traces");
    public static readonly EvidenceSource Deployment = new("Deployment");
    public static readonly EvidenceSource Alert = new("Alert");
    public static readonly EvidenceSource Manual = new("Manual");

    private EvidenceSource(string value) => Value = value;

    public string Value { get; init; }

    public static bool TryParse(string? value, out EvidenceSource? source)
    {
        source = value?.Trim() switch
        {
            var v when string.Equals(v, "Logs", StringComparison.OrdinalIgnoreCase) => Logs,
            var v when string.Equals(v, "Metrics", StringComparison.OrdinalIgnoreCase) => Metrics,
            var v when string.Equals(v, "Traces", StringComparison.OrdinalIgnoreCase) => Traces,
            var v when string.Equals(v, "Deployment", StringComparison.OrdinalIgnoreCase) => Deployment,
            var v when string.Equals(v, "Alert", StringComparison.OrdinalIgnoreCase) => Alert,
            var v when string.Equals(v, "Manual", StringComparison.OrdinalIgnoreCase) => Manual,
            _ => null
        };
        return source is not null;
    }

    public static EvidenceSource FromString(string value)
    {
        if (TryParse(value, out var source))
        {
            return source!;
        }

        throw new ArgumentException($"Invalid evidence source '{value}'.", nameof(value));
    }

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
