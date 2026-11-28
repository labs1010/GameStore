using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog.Context;
namespace Platform.EventBus;
public interface IGameEventHandler { Task HandleAsync(GameEvent e, CancellationToken ct); }
public sealed class PermanentEventException(string message) : Exception(message) { }
public static class RetryPolicy
{
    public const int MaxRetries = 3;
    public static bool CanRetry(int count, bool transient) => transient && count >= 0 && count < MaxRetries;
    public static int ReadCount(IDictionary<string,object?>? headers) => headers is not null && headers.TryGetValue("x-retry-count", out var value) ? value switch { int i when i >= 0 => i, long l when l >= 0 && l <= int.MaxValue => (int)l, _ => -1 } : 0;
}
public abstract class CatalogEventsConsumer(IConnection connection, IServiceScopeFactory scopes, ILogger logger, string queue) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var ch = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await Topology.DeclareTopologyAsync(ch, stoppingToken);
                await ch.BasicQosAsync(0, 10, false, stoppingToken);
                var ended = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                var consumer = new AsyncEventingBasicConsumer(ch);
                consumer.ShutdownAsync += (_, _) => { ended.TrySetResult(true); return Task.CompletedTask; };
                consumer.UnregisteredAsync += (_, _) => { ended.TrySetResult(true); return Task.CompletedTask; };
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try { await OnMessageAsync(ch, ea, stoppingToken); }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
                    catch (Exception ex) { logger.LogError(ex, "Delivery settlement failed {Queue}; channel will be reopened", queue); ended.TrySetResult(true); }
                };
                await ch.BasicConsumeAsync(queue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
                await ended.Task.WaitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Consumer subscription failed {Queue}", queue); }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
    private async Task OnMessageAsync(IChannel ch, BasicDeliverEventArgs ea, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var headers = ea.BasicProperties.Headers;
        var parent = TracePropagation.Extract(headers);
        var previous = Baggage.Current; Baggage.Current = parent.Baggage;
        using var activity = TracePropagation.Source.StartActivity($"{queue} process", ActivityKind.Consumer, parent.ActivityContext);
        activity?.SetTag("messaging.system", "rabbitmq"); activity?.SetTag("messaging.destination.name", queue); activity?.SetTag("messaging.message.id", ea.BasicProperties.MessageId);
        var correlation = TracePropagation.Header(headers,"x-correlation-id"); var count = RetryPolicy.ReadCount(headers);
        using var context = LogContext.PushProperty("CorrelationId", correlation);
        using var scope = logger.BeginScope(new Dictionary<string,object?> { ["EventType"] = ea.BasicProperties.Type, ["EventId"] = ea.BasicProperties.MessageId, ["CorrelationId"] = correlation, ["TraceId"] = activity?.TraceId.ToString(), ["Queue"] = queue, ["RoutingKey"] = ea.RoutingKey, ["RetryCount"] = count });
        GameEvent? e = null;
        try
        {
            e = EventContracts.ReadGame(ea.BasicProperties.Type, ea.Body.Span);
            if (count < 0 || !Guid.TryParse(ea.BasicProperties.MessageId, out var messageId) || messageId != e.EventId || (correlation ?? "") != (e.CorrelationId ?? "") || headers is null || !headers.TryGetValue("x-schema-version", out var schema) || schema is not int schemaVersion || schemaVersion != e.SchemaVersion) throw new JsonException("Invalid message metadata");
            await using var serviceScope = scopes.CreateAsyncScope();
            await serviceScope.ServiceProvider.GetRequiredService<IGameEventHandler>().HandleAsync(e, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error); MessagingMetrics.Errors.Add(1);
            logger.LogError(ex, "Processing failed {GameId} {EventId} {ElapsedMs}", e?.GameId, ea.BasicProperties.MessageId, sw.Elapsed.TotalMilliseconds);
            // Unknown failures are bounded as well; explicit validation failures are permanent.
            if (!RetryPolicy.CanRetry(count, ex is not (JsonException or PermanentEventException or ArgumentException)))
            {
                await ch.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
                MessagingMetrics.DeadLettered.Add(1); logger.LogWarning("Nack to DLQ {Queue} {EventId}", queue, ea.BasicProperties.MessageId);
            }
            else
            {
                await Task.Delay(TimeSpan.FromSeconds(count + 1), ct);
                var props = new BasicProperties(ea.BasicProperties) { Headers = headers is null ? new Dictionary<string,object?>() : new Dictionary<string,object?>(headers) };
                props.Headers["x-retry-count"] = count + 1;
                await using var retry = await connection.CreateChannelAsync(RabbitMqEventPublisher.ConfirmOptions, ct);
                // Default exchange routes only to the failing consumer. Confirm before Ack.
                await retry.BasicPublishAsync("", queue, mandatory: true, basicProperties: props, body: ea.Body, cancellationToken: ct);
                await ch.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: ct);
                MessagingMetrics.Retries.Add(1); logger.LogWarning("Retry confirmed, original Ack {Queue} {RetryCount}", queue, count + 1);
            }
            return;
        }
        finally { Baggage.Current = previous; MessagingMetrics.Duration.Record(sw.Elapsed.TotalMilliseconds); }
        await ch.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: ct);
        MessagingMetrics.Processed.Add(1); logger.LogInformation("Ack {EventId} {GameId} {ElapsedMs}", e.EventId, e.GameId, sw.Elapsed.TotalMilliseconds);
    }
}
