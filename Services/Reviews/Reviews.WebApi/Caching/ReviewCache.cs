using Platform.Caching;
using Reviews.Application.Caching;

namespace Reviews.WebApi.Caching;

public sealed class ReviewCache(TwoLevelCache cache) : IReviewCache
{
    public Task<T?> ReadAsync<T>(string key, Func<CancellationToken, Task<T?>> load, CancellationToken ct) where T : class
        => cache.GetOrCreateAsync(CacheKeys.Scope, key, load, ct, localTtl: TimeSpan.FromSeconds(60), distributedTtl: TimeSpan.FromMinutes(5));
    public Task InvalidateAsync(string reason) => cache.InvalidateWithAggregatorAsync(CacheKeys.Scope, reason);
}
