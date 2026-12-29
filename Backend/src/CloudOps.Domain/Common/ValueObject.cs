namespace CloudOps.Domain.Common;

/// <summary>
/// Base class for immutable value objects that compare by atomic values rather than reference.
/// </summary>
public abstract class ValueObject
{
    protected static bool EqualOperator<TValueObject>(TValueObject? left, TValueObject? right)
        where TValueObject : ValueObject
    {
        if (ReferenceEquals(left, null) ^ ReferenceEquals(right, null))
        {
            return false;
        }
        return ReferenceEquals(left, null) || left.Equals(right);
    }

    protected static bool NotEqualOperator<TValueObject>(TValueObject? left, TValueObject? right)
        where TValueObject : ValueObject
    {
        return !EqualOperator(left, right);
    }

    protected abstract IEnumerable<object?> GetAtomicValues();

    public override bool Equals(object? obj)
    {
        if (obj == null || obj.GetType() != GetType())
        {
            return false;
        }

        var other = (ValueObject)obj;
        return GetAtomicValues().SequenceEqual(other.GetAtomicValues());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var value in GetAtomicValues())
        {
            hash.Add(value);
        }
        return hash.ToHashCode();
    }
}
