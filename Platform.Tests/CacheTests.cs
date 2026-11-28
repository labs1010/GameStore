using System.Diagnostics.Metrics;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Caching;
using Xunit;
namespace Platform.Tests;
public sealed class CacheTests
{
    public sealed record Item(string Name);
    private sealed class FakeRedis : IDistributedCache
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string,byte[]> data=new();
        public int Reads, Writes; public bool Offline;
        private void Check(CancellationToken ct=default) { ct.ThrowIfCancellationRequested(); if(Offline) throw new InvalidOperationException("Redis offline"); }
        public byte[]? Get(string key) { Check(); Interlocked.Increment(ref Reads); return data.TryGetValue(key,out var value)?value:null; }
        public Task<byte[]?> GetAsync(string key,CancellationToken token=default) { Check(token); return Task.FromResult(Get(key)); }
        public void Set(string key,byte[] value,DistributedCacheEntryOptions options) { Check(); Interlocked.Increment(ref Writes); data[key]=value; }
        public Task SetAsync(string key,byte[] value,DistributedCacheEntryOptions options,CancellationToken token=default) { Check(token);Set(key,value,options);return Task.CompletedTask; }
        public void Remove(string key)=>data.TryRemove(key,out _);
        public Task RemoveAsync(string key,CancellationToken token=default) { Remove(key); return Task.CompletedTask; }
        public void Refresh(string key) { }
        public Task RefreshAsync(string key,CancellationToken token=default)=>Task.CompletedTask;
    }
    private static ServiceProvider Provider()=>new ServiceCollection().AddMetrics().BuildServiceProvider();
    private static TwoLevelCache Create(IServiceProvider sp,IDistributedCache redis)=>new(new CacheMetrics(sp.GetRequiredService<IMeterFactory>()),NullLogger<TwoLevelCache>.Instance,redis);
    [Fact] public async Task DoubleMissThenL1AndL2()
    {
        using var sp=Provider();var redis=new FakeRedis();using var first=Create(sp,redis);using var second=Create(sp,redis);int loads=0;
        Task<Item?> Read(CancellationToken _) { loads++; return Task.FromResult<Item?>(new("db")); }
        Assert.Equal("db",(await first.GetOrCreateAsync("catalog","game:1",Read,default))!.Name);
        Assert.Equal(1,loads);Assert.True(redis.Writes>0);int reads=redis.Reads;
        Assert.Equal("db",(await first.GetOrCreateAsync("catalog","game:1",Read,default))!.Name);
        // One generation lookup, but no payload/DB read on an L1 hit.
        Assert.Equal(reads+1,redis.Reads);Assert.Equal(1,loads);
        Assert.Equal("db",(await second.GetOrCreateAsync("catalog","game:1",Read,default))!.Name);
        Assert.Equal(1,loads);Assert.True(redis.Reads>reads);
    }
    [Fact] public async Task InvalidationPreventsStaleRefill()
    {
        using var sp=Provider();var redis=new FakeRedis();using var cache=Create(sp,redis);using var other=Create(sp,redis);
        var started=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var proceed=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var old=cache.GetOrCreateAsync<Item>("catalog","game:1",async ct=>{started.SetResult();await proceed.Task.WaitAsync(ct);return new("old");},default);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));await cache.InvalidateWithAggregatorAsync("catalog","PUT committed");proceed.SetResult();await old;
        Assert.Equal("new",(await other.GetOrCreateAsync<Item>("catalog","game:1",_=>Task.FromResult<Item?>(new("new")),default))!.Name);
        Assert.Equal("new",(await cache.GetOrCreateAsync<Item>("catalog","game:1",_=>throw new Exception("Unexpected DB read"),default))!.Name);
    }
    [Fact] public async Task RemoteInvalidationReplacesAnAlreadyWarmL1()
    {
        using var sp=Provider();var redis=new FakeRedis();using var writer=Create(sp,redis);using var reader=Create(sp,redis);
        string value="old"; int loads=0;
        Task<Item?> Load(CancellationToken _) { loads++; return Task.FromResult<Item?>(new(value)); }
        await reader.GetOrCreateAsync("catalog","game:1",Load,default);
        value="new"; await writer.InvalidateAsync("catalog","committed");
        Assert.Equal("new",(await reader.GetOrCreateAsync("catalog","game:1",Load,default))!.Name);
        Assert.Equal(2,loads);
    }
    [Fact] public async Task RedisFailureAndRecovery()
    {
        using var sp=Provider();var redis=new FakeRedis();using var cache=Create(sp,redis);string value="old";int calls=0;
        Task<Item?> Load(CancellationToken _) {calls++;return Task.FromResult<Item?>(new(value));}
        await cache.GetOrCreateAsync("catalog","game:1",Load,default);redis.Offline=true;value="new";
        await cache.InvalidateWithAggregatorAsync("catalog","committed");
        Assert.Equal("new",(await cache.GetOrCreateAsync("catalog","game:1",Load,default))!.Name);
        redis.Offline=false;await cache.RetryPendingAsync(default);
        Assert.Equal("new",(await cache.GetOrCreateAsync("catalog","game:1",Load,default))!.Name);Assert.True(calls>=2);
    }
    [Fact] public async Task NoPartialOrExpiredEntriesAndCancellation()
    {
        using var sp=Provider();var redis=new FakeRedis();using var cache=Create(sp,redis);int loads=0;
        Task<Item?> Load(CancellationToken _) {loads++;return Task.FromResult<Item?>(new("partial"));}
        for(int i=0;i<2;i++) await cache.GetOrCreateAsync("aggregator","order",Load,default,localTtl:TimeSpan.Zero,cacheable:_=>false);
        Assert.Equal(2,loads);Assert.Equal(0,redis.Writes);
        await cache.GetOrCreateAsync("catalog","short",Load,default,localTtl:TimeSpan.FromMilliseconds(15),distributedTtl:TimeSpan.FromMilliseconds(30));
        await Task.Delay(100);await cache.GetOrCreateAsync("catalog","short",Load,default);Assert.Equal(4,loads);
        using var cts=new CancellationTokenSource();cts.Cancel();await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>cache.GetOrCreateAsync("catalog","x",Load,cts.Token));
    }
    [Fact] public async Task OversizedEntryDoesNotOccupyL1()
    {
        using var sp=Provider();var redis=new FakeRedis();using var cache=Create(sp,redis);
        var value=new Item(new string('x',10_250_000));
        await cache.GetOrCreateAsync<Item>("catalog","big",_=>Task.FromResult<Item?>(value),default);
        int reads=redis.Reads;
        var result=await cache.GetOrCreateAsync<Item>("catalog","big",_=>throw new Exception("Unexpected DB read"),default);
        Assert.Equal(value,result);Assert.True(redis.Reads>reads);
    }
    [Fact] public async Task CountersByLevel()
    {
        using var sp=Provider();var seen=new List<(string Name,string? Level,long Value)>();using var listener=new MeterListener();
        listener.InstrumentPublished=(instrument,l)=>{if(instrument.Meter.Name==CacheMetrics.MeterName)l.EnableMeasurementEvents(instrument);};
        listener.SetMeasurementEventCallback<long>((instrument,value,tags,_)=>{string? level=null;foreach(var tag in tags)if(tag.Key=="cache.level")level=tag.Value?.ToString();seen.Add((instrument.Name,level,value));});listener.Start();
        using var cache=Create(sp,new FakeRedis());Task<Item?> Read(CancellationToken _)=>Task.FromResult<Item?>(new("db"));
        await cache.GetOrCreateAsync("catalog","x",Read,default);await cache.GetOrCreateAsync("catalog","x",Read,default);
        Assert.Contains(seen,x=>x.Name=="cache.misses"&&x.Level=="L1"&&x.Value==1);Assert.Contains(seen,x=>x.Name=="cache.misses"&&x.Level=="L2");Assert.Contains(seen,x=>x.Name=="cache.hits"&&x.Level=="L1");
    }
}
