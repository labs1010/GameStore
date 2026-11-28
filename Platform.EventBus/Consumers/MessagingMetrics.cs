using System.Diagnostics.Metrics;
namespace Platform.EventBus;
public static class MessagingMetrics
{
    private static readonly Meter Meter = new("Platform.Messaging");
    public static readonly Counter<long> Published = Meter.CreateCounter<long>("messaging.published");
    public static readonly Counter<long> Processed = Meter.CreateCounter<long>("messaging.processed");
    public static readonly Counter<long> Errors = Meter.CreateCounter<long>("messaging.errors");
    public static readonly Counter<long> Retries = Meter.CreateCounter<long>("messaging.retries");
    public static readonly Counter<long> DeadLettered = Meter.CreateCounter<long>("messaging.dead_lettered");
    public static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("messaging.process.duration", "ms");
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string,long> Depths = new();
    private static readonly ObservableGauge<long> Depth = Meter.CreateObservableGauge("messaging.dlq.depth", () => Depths.Select(x => new Measurement<long>(x.Value, new KeyValuePair<string,object?>("queue",x.Key))));
    public static void SetDepth(string queue,long depth) => Depths[queue] = depth;
    public static void ClearDepth(string queue) => Depths.TryRemove(queue,out _);
}
