namespace Reviews.Domain;
public sealed class Author : ValueObject
{
    public string Alias { get; }
    public string UserId { get; }
    public string DisplayName { get; }
    public Author(string alias, string? userId = null, string? displayName = null)
    {
        Alias = Guard.Text(alias, 100, nameof(alias));
        UserId = Guard.Text(userId ?? LegacyId(alias), 200, nameof(userId));
        DisplayName = Guard.Text(displayName ?? alias, 100, nameof(displayName));
    }
    public static string LegacyId(string alias) => "legacy:" + alias;
    protected override IEnumerable<object?> GetEqualityComponents() { yield return Alias; yield return UserId; yield return DisplayName; }
}
public sealed class ReviewRating : ValueObject
{
    public int Value { get; }
    public ReviewRating(int value) { if (value is < 1 or > 5) throw new DomainException("Rating must be 1–5."); Value = value; }
    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
}
public sealed class ReviewText : ValueObject
{
    public string Value { get; }
    public ReviewText(string value) => Value = Guard.Text(value, 2000, nameof(value));
    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
}
public static class Guard
{
    public static string Text(string? value, int max, string field) => !string.IsNullOrWhiteSpace(value) && value.Length <= max ? value : throw new DomainException($"Invalid {field}.");
    public static long Game(long value) => value > 0 ? value : throw new DomainException("GameId must be positive.");
    public static Author Author(Author? value) => value ?? throw new DomainException("Author required.");
}
