using Platform.EventBus;
using Platform.Caching;
using Orders.Dal;
using Orders.Bll.Caching;
using RabbitMQ.Client;
namespace Orders.Api.IntegrationEvents;
public sealed class GameEventsConsumer(IConnection connection, IServiceScopeFactory scopes, ILogger<GameEventsConsumer> logger)
    : CatalogEventsConsumer(connection, scopes, logger, Topology.OrdersQueue) { }
public sealed class GameProjectionHandler(IUnitOfWork work, TwoLevelCache cache, ILogger<GameProjectionHandler> logger) : IProjectionHandler
{
    public async Task ApplyAsync(GameEvent e, CancellationToken ct)
    {
        // All four event types carry the same complete projection, including tombstones.
        var uow = (UnitOfWork)work;
        await uow.BeginTransactionAsync(ct);
        string result;
        try
        {
            result = await uow.ApplyGameSnapshotAsync(e.EventId, e.GameId, e.Name, e.Price, Convert.FromHexString(e.SourceVersion), e.IsDeleted, ct);
            await uow.CommitAsync(ct);
        }
        catch { await uow.RollbackAsync(); throw; }
        logger.LogInformation("GameSnapshot {Result} {GameId} {EventId}", result, e.GameId, e.EventId);
        // Even duplicates must retry invalidation after a previous post-commit failure.
        await CacheKeys.InvalidateAsync(cache, "CatalogEvent");
    }
}
