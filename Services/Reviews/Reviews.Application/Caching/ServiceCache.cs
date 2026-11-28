using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Platform.Caching;
namespace Reviews.Application.Caching;
// Actual cache instance used by existing CacheKeys.ReadAsync/InvalidateAsync.
public static class ServiceCache
{
    public static TwoLevelCache Create(IServiceProvider services, bool enabled)
    {
        // Owned by the singleton TwoLevelCache, not shared with framework caches.
        IMemoryCache local = new MemoryCache(new MemoryCacheOptions { SizeLimit = 10_000, CompactionPercentage = 0.25, TrackStatistics = true });
        return new TwoLevelCache(services.GetRequiredService<CacheMetrics>(), services.GetRequiredService<ILogger<TwoLevelCache>>(),
            services.GetService<IDistributedCache>(), enabled, localCache: local, localPriority: CacheItemPriority.Normal);
    }
}
