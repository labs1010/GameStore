using System.Diagnostics;
using System.Diagnostics.Metrics;
namespace Reviews.WebApi.Metrics;
public sealed class ReviewMetrics
{
    private readonly Dictionary<string, Counter<long>> counters;
    private readonly Histogram<double> duration;
    private long active;
    public ReviewMetrics(IMeterFactory meterFactory)
    {
        var meter=meterFactory.Create("Reviews.WebApi");
        counters=new() { ["created"]=meter.CreateCounter<long>("reviews.created"), ["updated"]=meter.CreateCounter<long>("reviews.updated"), ["deleted"]=meter.CreateCounter<long>("reviews.deleted") };
        duration=meter.CreateHistogram<double>("reviews.operation.duration", "ms");
        meter.CreateObservableGauge("reviews.operations.active",()=>Interlocked.Read(ref active),"{operation}");
    }
    public Operation Begin(string operation)
    {
        if(operation is not ("create" or "update" or "delete")) throw new ArgumentOutOfRangeException(nameof(operation));
        Interlocked.Increment(ref active); return new Operation(this,operation);
    }
    public sealed class Operation(ReviewMetrics owner,string operation) : IDisposable
    {
        private readonly Stopwatch watch=Stopwatch.StartNew();
        private bool success, disposed;
        public void Success(string? counter=null)
        {
            if(success) return;
            if(counter is not null) { owner.counters[counter].Add(1); }
            success=true;
        }
        public void Dispose()
        {
            if(disposed) return; disposed=true;
            Interlocked.Decrement(ref owner.active);
            owner.duration.Record(watch.Elapsed.TotalMilliseconds,new KeyValuePair<string,object?>("operation",operation),new KeyValuePair<string,object?>("status",success?"success":"failure"));
        }
    }
}
