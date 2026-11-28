namespace Reviews.Domain;
public abstract class ValueObject
{
    protected abstract IEnumerable<object?> GetEqualityComponents();
    public sealed override bool Equals(object? obj) => obj is ValueObject v && v.GetType() == GetType() && GetEqualityComponents().SequenceEqual(v.GetEqualityComponents());
    public sealed override int GetHashCode() => GetEqualityComponents().Aggregate(GetType().GetHashCode(), (h, v) => HashCode.Combine(h, v));
}
