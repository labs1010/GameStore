namespace Reviews.Application.Caching;

public interface IReviewCache
{
    Task<T?> ReadAsync<T>(string key, Func<CancellationToken, Task<T?>> load, CancellationToken ct) where T : class;
    Task InvalidateAsync(string reason);
}

public static class CacheKeys
{
    public const string Scope = "reviews";
    public static string Game(long id, int page, int size) => $"reviews:game:{id}:page:{page}:size:{size}";
    public static Task<T?> ReadAsync<T>(IReviewCache cache, string key, Func<CancellationToken, Task<T?>> load, CancellationToken ct) where T : class
        => cache.ReadAsync(key, load, ct);
    public static Task InvalidateAsync(IReviewCache cache, string reason) => cache.InvalidateAsync(reason);
}
