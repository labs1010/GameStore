using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
namespace Platform.EventBus;
public sealed class RabbitMqEventPublisher(IConnection connection, ILogger<RabbitMqEventPublisher> logger) : IEventPublisher
{
    public static readonly CreateChannelOptions ConfirmOptions = new(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
    public async Task PublishAsync(IntegrationEvent e, CancellationToken ct)
    {
        var (exchange, key) = EventContracts.Route(e);
        using var activity = TracePropagation.Source.StartActivity($"{key} publish", ActivityKind.Producer);
        activity?.SetTag("messaging.system", "rabbitmq"); activity?.SetTag("messaging.destination.name", exchange);
        using var scope = logger.BeginScope(new Dictionary<string,object?> { ["EventId"] = e.EventId, ["EventType"] = e.GetType().Name, ["CorrelationId"] = e.CorrelationId, ["GameId"] = (e as GameEvent)?.GameId, ["OrderId"] = (e as OrderStatusChangedEvent)?.OrderId });
        try
        {
            await using var channel = await connection.CreateChannelAsync(ConfirmOptions, ct);
            await Topology.DeclareTopologyAsync(channel, ct);
            var props = new BasicProperties { Persistent = true, ContentType = "application/json", MessageId = e.EventId.ToString(), Type = e.GetType().Name,
                Headers = new Dictionary<string, object?> { ["x-correlation-id"] = e.CorrelationId ?? "", ["x-schema-version"] = e.SchemaVersion } };
            TracePropagation.Inject(props);
            var body = JsonSerializer.SerializeToUtf8Bytes(e, e.GetType(), EventContracts.Options);
            // Orders status is an intentionally unbound extension point; catalog MUST route.
            await channel.BasicPublishAsync(exchange, key, mandatory: e is GameEvent, basicProperties: props, body: body, cancellationToken: ct);
            MessagingMetrics.Published.Add(1); logger.LogInformation("Confirmed publish {Exchange}/{RoutingKey} {EventId}", exchange, key, e.EventId);
        }
        catch (Exception ex) { MessagingMetrics.Errors.Add(1); activity?.SetStatus(ActivityStatusCode.Error); logger.LogError(ex, "Publish failed {RoutingKey} {EventId}", key, e.EventId); throw; }
    }
}
