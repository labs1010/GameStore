namespace Orders.Bll.Caching;
public static class CacheKeys { public const string Scope = "orders"; public const string Games = "orders:games";
    public static Task<T?> ReadAsync<T>(Platform.Caching.TwoLevelCache cache,Func<CancellationToken,Task<T?>> load,CancellationToken ct) where T:class
        => cache.GetOrCreateAsync(Scope,Games,load,ct,localTtl:TimeSpan.FromSeconds(60),distributedTtl:TimeSpan.FromMinutes(5));
    public static Task InvalidateAsync(Platform.Caching.TwoLevelCache cache,string reason) => cache.InvalidateWithAggregatorAsync(Scope,reason);
}
