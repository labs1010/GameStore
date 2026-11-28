using System.Diagnostics.Metrics;
namespace Platform.Caching;
public sealed class CacheMetrics
{
    public const string MeterName = "GameStore.Cache";
    private readonly Meter meter;
    private readonly Counter<long> hits, misses, invalidations, evictions;
    private readonly Histogram<double> duration;
    private long hitCount, missCount;
    public long Hits => Interlocked.Read(ref hitCount);
    public long Misses => Interlocked.Read(ref missCount);
    public CacheMetrics(IMeterFactory factory)
    {
        meter = factory.Create(MeterName);
        hits = meter.CreateCounter<long>("cache.hits"); misses = meter.CreateCounter<long>("cache.misses");
        invalidations = meter.CreateCounter<long>("cache.invalidations"); evictions = meter.CreateCounter<long>("cache.evictions");
        duration = meter.CreateHistogram<double>("cache.operation.duration", "ms");
    }
    public void RegisterLocalSize(Func<long> measure) => meter.CreateObservableGauge("cache.local.size",measure,"KiB");
    public void Hit(string level) { Interlocked.Increment(ref hitCount); hits.Add(1, new KeyValuePair<string,object?>("cache.level", level)); }
    public void Miss(string level) { Interlocked.Increment(ref missCount); misses.Add(1, new KeyValuePair<string,object?>("cache.level", level)); }
    public void Invalidate() => invalidations.Add(1);
    public void Evict() => evictions.Add(1);
    public void Duration(double ms) => duration.Record(ms);
}
