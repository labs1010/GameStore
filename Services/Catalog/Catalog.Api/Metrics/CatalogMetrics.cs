using System.Diagnostics;
using System.Diagnostics.Metrics;
namespace Catalog.Api.Metrics;
public sealed class CatalogMetrics
{
    private readonly Dictionary<string, Counter<long>> counters;
    private readonly Histogram<double> duration;
    private long active;
    public CatalogMetrics(IMeterFactory meterFactory)
    {
        var meter=meterFactory.Create("Catalog.Api");
        counters=new() { ["created"]=meter.CreateCounter<long>("games.created"), ["updated"]=meter.CreateCounter<long>("games.updated"), ["deleted"]=meter.CreateCounter<long>("games.deleted") };
        duration=meter.CreateHistogram<double>("catalog.operation.duration", "ms");
        meter.CreateObservableGauge("catalog.operations.active",()=>Interlocked.Read(ref active),"{operation}");
    }
    public Operation Begin(string operation)
    {
        if(operation is not ("create" or "update" or "price" or "delete")) throw new ArgumentOutOfRangeException(nameof(operation));
        Interlocked.Increment(ref active); return new Operation(this,operation);
    }
    public sealed class Operation(CatalogMetrics owner,string operation) : IDisposable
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
