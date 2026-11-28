using Platform.EventBus;
using Platform.Caching;
using Reviews.Infrastructure;
using Reviews.Application.Caching;
using RabbitMQ.Client;
namespace Reviews.WebApi.IntegrationEvents;
public sealed class GameEventsConsumer(IConnection connection, IServiceScopeFactory scopes, ILogger<GameEventsConsumer> logger)
    : CatalogEventsConsumer(connection, scopes, logger, Topology.ReviewsQueue) { }
public sealed class GameProjectionHandler(MongoDbContext context, TwoLevelCache cache, ILogger<GameProjectionHandler> logger) : IProjectionHandler
{
    public async Task ApplyAsync(GameEvent e, CancellationToken ct)
    {
        var result = await new GameNameProjection(context).ApplyAsync(e.EventId, e.GameId, e.Name, e.SourceVersion, e.IsDeleted, ct);
        logger.LogInformation("Review/discussion gameName projection {Result} {GameId} {EventId}", result, e.GameId, e.EventId);
        await CacheKeys.InvalidateAsync(cache, "CatalogEvent");
    }
}
