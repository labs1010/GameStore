using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
namespace Platform.EventBus;
public sealed class TopologyService(IConnection connection, ILogger<TopologyService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await Topology.DeclareTopologyAsync(channel, stoppingToken);
                foreach (var queue in Topology.Queues)
                {
                    var info = await channel.QueueDeclarePassiveAsync(queue + ".dlq", stoppingToken);
                    MessagingMetrics.SetDepth(queue + ".dlq", info.MessageCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { foreach(var q in Topology.Queues) MessagingMetrics.ClearDepth(q + ".dlq"); logger.LogWarning(ex, "Topology or DLQ observation failed"); }
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}
