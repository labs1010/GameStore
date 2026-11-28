namespace Reviews.Application.Caching;
public static class CacheKeys { public const string Scope = "reviews"; public static string Game(long id,int page,int size) => $"reviews:game:{id}:page:{page}:size:{size}";
    public static Task<T?> ReadAsync<T>(Platform.Caching.TwoLevelCache cache,string key,Func<CancellationToken,Task<T?>> load,CancellationToken ct) where T:class
        => cache.GetOrCreateAsync(Scope,key,load,ct,localTtl:TimeSpan.FromSeconds(60),distributedTtl:TimeSpan.FromMinutes(5));
    public static Task InvalidateAsync(Platform.Caching.TwoLevelCache cache,string reason) => cache.InvalidateWithAggregatorAsync(Scope,reason);
}
