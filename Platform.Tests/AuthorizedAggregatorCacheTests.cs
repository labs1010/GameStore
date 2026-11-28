using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics.Metrics;
using Platform.Aggregator.Clients;
using Platform.Aggregator.DTOs;
using Platform.Aggregator.Services;
using Platform.Caching;
using Xunit;

namespace Platform.Tests;

public sealed class AuthorizedAggregatorCacheTests
{
    [Fact]
    public async Task CachePartitionAndOwnershipAreCheckedOnEveryRequest()
    {
        using var provider = new ServiceCollection().AddMetrics().AddDistributedMemoryCache().BuildServiceProvider();
        using var cache = new TwoLevelCache(new CacheMetrics(provider.GetRequiredService<IMeterFactory>()),
            NullLogger<TwoLevelCache>.Instance, provider.GetRequiredService<IDistributedCache>());
        var orders = new Orders();
        var aggregator = new OrderAggregator(orders, new Catalog(), new Reviews(), NullLogger<OrderAggregator>.Instance, cache);
        Assert.NotNull(await aggregator.GetAuthorizedFullOrderAsync(1, "partition-a", id => id == 7, default));
        Assert.NotNull(await aggregator.GetAuthorizedFullOrderAsync(1, "partition-a", id => id == 7, default));
        Assert.Equal(1, orders.Calls);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => aggregator.GetAuthorizedFullOrderAsync(1, "partition-a", _ => false, default));
        Assert.Equal(1, orders.Calls);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => aggregator.GetAuthorizedFullOrderAsync(1, "partition-b", _ => false, default));
        Assert.Equal(2, orders.Calls);
        Assert.NotNull(await aggregator.GetAuthorizedFullOrderAsync(1, "partition-b", id => id == 7, default));
        Assert.Equal(3, orders.Calls);
        await cache.InvalidateAsync("aggregator", "test");
        Assert.NotNull(await aggregator.GetAuthorizedFullOrderAsync(1, "partition-a", id => id == 7, default));
        Assert.Equal(4, orders.Calls);
    }
    private sealed class Orders : IOrdersClient
    {
        public int Calls;
        public Task<OrderDto?> GetOrderAsync(long id, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult<OrderDto?>(new OrderDto(id, 7, DateTime.UtcNow, "Draft", [], null, [], []));
        }
    }
    private sealed class Catalog : ICatalogClient
    {
        public Task<GameDto?> GetGameAsync(long id, CancellationToken ct) => throw new InvalidOperationException("No order items");
    }
    private sealed class Reviews : IReviewsClient
    {
        public Task<IReadOnlyList<ReviewDto>> GetForGameAsync(long id, CancellationToken ct) => throw new InvalidOperationException("No order items");
    }
}
