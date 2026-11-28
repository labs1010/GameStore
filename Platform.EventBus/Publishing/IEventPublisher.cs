using Microsoft.Extensions.Logging;
namespace Platform.EventBus;
public interface IEventPublisher { Task PublishAsync(IntegrationEvent e, CancellationToken ct); }
public static class PostCommit
{
    // The transaction is already committed. A failed publication is not a rollback.
    public static async Task PublishAsync(IEventPublisher? publisher, IntegrationEvent e, ILogger? logger)
    {
        if (publisher is null) return; // explicit legacy/local mode or isolated unit tests
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try { await publisher.PublishAsync(e, deadline.Token); }
        catch (Exception ex) { logger?.LogError(ex, "Committed change; publication failed {EventType} {EventId} {CorrelationId}. Reconciliation required", e.GetType().Name, e.EventId, e.CorrelationId); }
    }
}
