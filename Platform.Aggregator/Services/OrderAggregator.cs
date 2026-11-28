using System.Diagnostics;
using Grpc.Core;
using Platform.Caching;
using System.Text.Json;
using Platform.Aggregator.Clients;
using Platform.Aggregator.DTOs;
using Polly.CircuitBreaker;
using Polly.Timeout;
namespace Platform.Aggregator.Services;
public sealed class OrdersUnavailableException(Exception inner) : Exception("orders-api unavailable", inner) { }
public sealed class OrderAggregator(IOrdersClient orders, ICatalogClient catalog, IReviewsClient reviews, ILogger<OrderAggregator> logger, TwoLevelCache? cache = null)
{
    private static readonly ActivitySource Source = new("GameStore.Aggregator");
    public Task<FullOrderDto?> GetFullOrderAsync(long id, CancellationToken ct, bool bypassCache=false)
        => cache is null ? ReadAsync(id,ct) : cache.GetOrCreateAsync<FullOrderDto>("aggregator",$"aggregator:order:{id}:full",token=>ReadAsync(id,token),ct,
            localTtl:TimeSpan.Zero,distributedTtl:TimeSpan.FromSeconds(30),cacheable:result=>result.Warnings.Count==0,bypass:bypassCache);
    public async Task<FullOrderDto?> GetAuthorizedFullOrderAsync(long id, string partition, Func<long, bool> authorizeCustomer, CancellationToken ct)
    {
        // Partition is a hash of the validated bearer token, never the token itself.
        var result = cache is null
            ? await ReadAsync(id, ct, authorizeCustomer)
            : await cache.GetOrCreateAsync<FullOrderDto>("aggregator", $"aggregator:order:{id}:authorized:{partition}",
                token => ReadAsync(id, token, authorizeCustomer), ct, localTtl: TimeSpan.Zero,
                distributedTtl: TimeSpan.FromSeconds(30), cacheable: response => response.Warnings.Count == 0);
        // Re-evaluate ownership even on a cache hit (ownership mapping can change).
        if (result is not null && !authorizeCustomer(result.Order.CustomerId)) throw new UnauthorizedAccessException("Order ownership denied");
        return result;
    }
    public async Task<FullOrderDto?> ReadAsync(long id,CancellationToken ct,Func<long,bool>? authorizeCustomer=null)
    {
        using var span = Source.StartActivity("GetFullOrder"); span?.SetTag("order.id", id);
        OrderDto? order;
        try { order = await orders.GetOrderAsync(id, ct); }
        catch (Exception ex) when (IsUpstreamFailure(ex, ct)) { logger.LogWarning("Orders unavailable: {ErrorType}", ex.GetType().Name); throw new OrdersUnavailableException(ex); }
        if (order is null) return null;
        if(authorizeCustomer!=null && !authorizeCustomer(order.CustomerId))throw new UnauthorizedAccessException("Order ownership denied");
        if (order.Id != id || order.Items is null) throw new OrdersUnavailableException(new JsonException("Invalid order contract"));
        var ids = order.Items.Select(x => x.GameId).Distinct().ToArray();
        using var catalogGate = new SemaphoreSlim(4);
        using var reviewsGate = new SemaphoreSlim(4);
        var gameTasks = ids.Select(gameId => SafeAsync<GameDto>(async () =>
        {
            var game = await catalog.GetGameAsync(gameId, ct);
            if (game is null || game.Id != gameId) return (null, $"catalog-api: game {gameId} missing or inconsistent");
            return (game, (string?)null);
        }, "catalog-api", gameId, catalogGate, ct)).ToArray();
        var reviewTasks = ids.Select(gameId => SafeAsync<IReadOnlyList<ReviewDto>>(async () => ((await reviews.GetForGameAsync(gameId, ct)), (string?)null), "reviews-api", gameId, reviewsGate, ct)).ToArray();
        await Task.WhenAll(gameTasks.Cast<Task>().Concat(reviewTasks));
        var gameResults = await Task.WhenAll(gameTasks);
        var reviewResults = await Task.WhenAll(reviewTasks);
        ct.ThrowIfCancellationRequested();
        return new FullOrderDto(order, gameResults.Where(x => x.Data is not null).Select(x => x.Data!).ToArray(),
            reviewResults.Where(x => x.Data is not null).SelectMany(x => x.Data!).DistinctBy(x => x.Id).ToArray(),
            gameResults.Select(x => x.Warning).Concat(reviewResults.Select(x => x.Warning)).OfType<string>().ToArray());
    }
    private async Task<(T? Data, string? Warning)> SafeAsync<T>(Func<Task<(T? Data, string? Warning)>> call, string service, long gameId, SemaphoreSlim gate, CancellationToken ct) where T : class
    {
        await gate.WaitAsync(ct);
        try { return await call(); }
        catch (Exception ex) when (IsUpstreamFailure(ex, ct))
        {
            logger.LogWarning("{Service} unavailable for game {GameId}: {ErrorType}", service, gameId, ex.GetType().Name);
            return (null, $"{service} unavailable for game {gameId}");
        }
        finally { gate.Release(); }
    }
    private static bool IsUpstreamFailure(Exception ex, CancellationToken ct) => !ct.IsCancellationRequested && (ex is HttpRequestException { StatusCode: not (System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden) } or OperationCanceledException or TimeoutRejectedException or BrokenCircuitException || ex is RpcException rpc && (rpc.StatusCode is StatusCode.Unavailable or StatusCode.ResourceExhausted or StatusCode.DeadlineExceeded));
}
