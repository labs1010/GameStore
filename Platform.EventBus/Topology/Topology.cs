using RabbitMQ.Client;
namespace Platform.EventBus;
public static class Topology
{
    public const string OrdersQueue = "orders.catalog-sync", ReviewsQueue = "reviews.catalog-sync", Dlx = "catalog-events.dlx";
    public static readonly string[] Queues = [OrdersQueue, ReviewsQueue];
    public static async Task DeclareTopologyAsync(IChannel ch, CancellationToken ct)
    {
        foreach (var exchange in new[] { "catalog-events", "orders-events" })
            await ch.ExchangeDeclareAsync(exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await ch.ExchangeDeclareAsync(Dlx, ExchangeType.Direct, durable: true, cancellationToken: ct);
        foreach (var queue in Queues)
        {
            await ch.QueueDeclareAsync(queue + ".dlq", durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
            await ch.QueueBindAsync(queue + ".dlq", Dlx, queue + ".dlq", cancellationToken: ct);
            await ch.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?> { ["x-dead-letter-exchange"] = Dlx, ["x-dead-letter-routing-key"] = queue + ".dlq" }, cancellationToken: ct);
            await ch.QueueBindAsync(queue, "catalog-events", "game.*", cancellationToken: ct);
        }
    }
}
