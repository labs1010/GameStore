using System.Collections.Concurrent;
using StackExchange.Redis;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
namespace Platform.Caching;

// Scope generations make old in-flight writes unreachable after invalidation.
// Redis generation is checked before using L1 so replicas do not serve an invalidated generation.
public sealed class TwoLevelCache : IDisposable
{
    public static readonly ActivitySource Source = new("GameStore.Cache");
    private readonly IMemoryCache memory;
    private IMemoryCache Local => memory;
    private readonly ConcurrentDictionary<string,string> generations = new();
    private readonly ConcurrentDictionary<string,byte> pending = new();
    private readonly SemaphoreSlim[] gates = Enumerable.Range(0,64).Select(_ => new SemaphoreSlim(1)).ToArray();
    private readonly IDistributedCache? redis;
    private readonly CacheMetrics metrics;
    private readonly ILogger<TwoLevelCache> log;
    private readonly bool enabled;
    private readonly CacheItemPriority localPriority;
    private volatile bool degraded;
    public TwoLevelCache(CacheMetrics metrics, ILogger<TwoLevelCache> log, IDistributedCache? redis = null, bool enabled = true, MemoryCacheOptions? localOptions = null, IMemoryCache? localCache = null, CacheItemPriority localPriority = CacheItemPriority.Normal)
    { memory = localCache ?? new MemoryCache(localOptions ?? new MemoryCacheOptions { SizeLimit = 10_000, TrackStatistics = true }); this.localPriority=localPriority; this.redis=redis; this.metrics=metrics; this.log=log; this.enabled=enabled; metrics.RegisterLocalSize(()=>memory.GetCurrentStatistics()?.CurrentEstimatedSize ?? 0); }
    public object Statistics => new { entries = memory.GetCurrentStatistics()?.CurrentEntryCount, size = memory.GetCurrentStatistics()?.CurrentEstimatedSize, hits=metrics.Hits, misses=metrics.Misses, redisConfigured=redis is not null, degraded, pending=pending.Count, enabled };
    public sealed record Entry<T>(T Value, DateTimeOffset ExpiresAt);
    private string LocalVersion(string scope) => generations.GetOrAdd(scope, "0");
    private static string VersionKey(string scope) => $"gs:v1:generation:{scope}";
    private async Task<string?> RemoteVersion(string scope, CancellationToken ct)
    {
        if (redis is null || pending.ContainsKey(scope)) return null;
        try { var value = await redis.GetStringAsync(VersionKey(scope), ct).WaitAsync(TimeSpan.FromSeconds(2), ct); degraded=false; return value ?? "0"; }
        catch (Exception ex) when (!ct.IsCancellationRequested && (ex is RedisConnectionException or RedisTimeoutException or TimeoutException or InvalidOperationException or System.IO.IOException or JsonException))
        { degraded=true; log.LogWarning("Redis version unavailable {ErrorType}", ex.GetType().Name); return null; }
    }
    private void StoreLocal<T>(string key, Entry<T> entry, int size, TimeSpan l1)
    {
        var remaining = entry.ExpiresAt - DateTimeOffset.UtcNow;
        if (l1 <= TimeSpan.Zero || remaining <= TimeSpan.Zero || size > 10_000) return;
        var ttl = remaining < l1 ? remaining : l1;
        Local.Set(key, entry, new MemoryCacheEntryOptions { Size = Math.Max(1,size), AbsoluteExpirationRelativeToNow = ttl,
            SlidingExpiration = TimeSpan.FromTicks(Math.Max(1,ttl.Ticks/2)), Priority = localPriority }
            .RegisterPostEvictionCallback((_,_,_,_) => metrics.Evict()));
    }
    public async Task<T?> GetOrCreateAsync<T>(string scope, string key, Func<CancellationToken,Task<T?>> factory, CancellationToken ct,
        TimeSpan? localTtl = null, TimeSpan? distributedTtl = null, Func<T,bool>? cacheable = null, bool bypass = false) where T:class
    {
        ct.ThrowIfCancellationRequested();
        if (!enabled || bypass) return await factory(ct);
        using var span = Source.StartActivity("cache.get_or_create"); span?.SetTag("cache.scope",scope);
        var sw = Stopwatch.StartNew();
        var l1 = localTtl ?? TimeSpan.FromSeconds(60); var l2 = distributedTtl ?? TimeSpan.FromMinutes(5);
        if (l1 < TimeSpan.Zero || l2 <= TimeSpan.Zero || l1 > l2) throw new ArgumentOutOfRangeException(nameof(localTtl));
        var gate = gates[(int)((uint)StringComparer.Ordinal.GetHashCode(key) % (uint)gates.Length)];
        await gate.WaitAsync(ct);
        try
        {
            if (pending.ContainsKey(scope)) { await FlushAsync(scope, ct); ct.ThrowIfCancellationRequested(); }
            var localVersion = LocalVersion(scope);
            var remoteVersion = await RemoteVersion(scope,ct);
            ct.ThrowIfCancellationRequested();
            var localKey = $"{scope}:{localVersion}:{remoteVersion}:{key}";
            var canUseLocal = redis is null || remoteVersion is not null;
            if (canUseLocal && !pending.ContainsKey(scope) && l1 > TimeSpan.Zero && Local.TryGetValue(localKey, out Entry<T>? local) && local is not null)
            { metrics.Hit("L1"); log.LogDebug("Cache hit {Level} {Key} remaining {TtlMs}","L1",key,(local.ExpiresAt-DateTimeOffset.UtcNow).TotalMilliseconds); return local.Value; }
            if (l1 > TimeSpan.Zero) { metrics.Miss("L1"); log.LogDebug("Cache miss {Level} {Key}","L1",key); }
            var remoteKey = $"gs:v1:{scope}:{remoteVersion}:{key}";
            ct.ThrowIfCancellationRequested();
            if (remoteVersion is not null)
            {
                try
                {
                    var bytes = await redis!.GetAsync(remoteKey,ct).WaitAsync(TimeSpan.FromSeconds(2),ct);
                    if (bytes is not null && JsonSerializer.Deserialize<Entry<T>>(bytes) is { } entry && entry.ExpiresAt > DateTimeOffset.UtcNow && LocalVersion(scope)==localVersion)
                    { metrics.Hit("L2"); log.LogDebug("Cache hit {Level} {Key} size {Size} remaining {TtlMs}","L2",key,bytes.Length,(entry.ExpiresAt-DateTimeOffset.UtcNow).TotalMilliseconds); StoreLocal(localKey,entry,Units(bytes.Length),l1); return entry.Value; }
                }
                catch (Exception ex) when (!ct.IsCancellationRequested && (ex is RedisConnectionException or RedisTimeoutException or TimeoutException or InvalidOperationException or System.IO.IOException or JsonException))
                { degraded=true; remoteVersion=null; log.LogWarning("Redis read failed {ErrorType}",ex.GetType().Name); }
            }
            metrics.Miss("L2"); log.LogDebug("Cache miss {Level} {Key}; loading source","L2",key);
            var value = await factory(ct); ct.ThrowIfCancellationRequested();
            if (value is null || (cacheable is not null && !cacheable(value)) || pending.ContainsKey(scope) || LocalVersion(scope)!=localVersion) return value;
            var fresh = new Entry<T>(value, DateTimeOffset.UtcNow+l2);
            var encoded = JsonSerializer.SerializeToUtf8Bytes(fresh);
            if (remoteVersion is not null)
            {
                try { await redis!.SetAsync(remoteKey,encoded,new DistributedCacheEntryOptions { AbsoluteExpiration=fresh.ExpiresAt },ct).WaitAsync(TimeSpan.FromSeconds(2),ct); }
                catch(Exception ex) when (!ct.IsCancellationRequested && (ex is RedisConnectionException or RedisTimeoutException or TimeoutException or InvalidOperationException or System.IO.IOException or JsonException)) { degraded=true; log.LogWarning("Redis write failed {ErrorType}",ex.GetType().Name); }
            }
            if ((redis is null || remoteVersion is not null) && LocalVersion(scope)==localVersion && !pending.ContainsKey(scope)) StoreLocal(localKey,fresh,Units(encoded.Length),l1);
            log.LogDebug("Cache fill {Key} size {Size} TTL {TtlMs}",key,encoded.Length,l2.TotalMilliseconds);
            ct.ThrowIfCancellationRequested(); return value;
        }
        finally { gate.Release(); metrics.Duration(sw.Elapsed.TotalMilliseconds); }
    }
    private static int Units(int bytes) => Math.Max(1,(int)((bytes+1023L)/1024));
    private readonly SemaphoreSlim invalidationGate = new(1);
    private async Task FlushAsync(string scope, CancellationToken ct = default)
    {
        if (redis is null) return;
        await invalidationGate.WaitAsync(ct);
        try
        {
            if (!pending.ContainsKey(scope)) return;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromSeconds(3));
            await redis.SetStringAsync(VersionKey(scope),Guid.NewGuid().ToString("N"),new DistributedCacheEntryOptions(),timeout.Token).WaitAsync(timeout.Token);
            pending.TryRemove(scope,out _); degraded=false;
        }
        catch(Exception ex) when (!ct.IsCancellationRequested) { degraded=true; log.LogWarning("Committed write: Redis invalidation pending {Scope} {ErrorType}",scope,ex.GetType().Name); }
        finally { invalidationGate.Release(); }
    }
    public async Task RetryPendingAsync(CancellationToken ct)
    { foreach(var scope in pending.Keys) { ct.ThrowIfCancellationRequested(); await FlushAsync(scope, ct); } }
    public async Task InvalidateAsync(string scope, string reason)
    {
        // After commit: do not use the request cancellation token for cache cleanup.
        await invalidationGate.WaitAsync();
        try { generations[scope]=Guid.NewGuid().ToString("N"); if(redis is not null) pending[scope]=0; }
        finally { invalidationGate.Release(); }
        metrics.Invalidate(); log.LogInformation("Cache invalidated {Scope} reason {Reason}",scope,reason);
        await FlushAsync(scope);
    }
    public async Task InvalidateWithAggregatorAsync(string scope,string reason)
    { await InvalidateAsync(scope,reason); await InvalidateAsync("aggregator",reason); }
    public void Dispose() { memory.Dispose(); foreach(var gate in gates) gate.Dispose(); invalidationGate.Dispose(); }
}
