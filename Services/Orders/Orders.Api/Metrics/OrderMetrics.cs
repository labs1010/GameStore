using System.Diagnostics;
using System.Diagnostics.Metrics;
namespace Orders.Api.Metrics;
public sealed class OrderMetrics
{
    private readonly Dictionary<string, Counter<long>> counters;
    private readonly Histogram<double> duration;
    private long active;
    public OrderMetrics(IMeterFactory meterFactory)
    {
        var meter=meterFactory.Create("Orders.Api");
        counters=new() { ["created"]=meter.CreateCounter<long>("orders.created"), ["confirmed"]=meter.CreateCounter<long>("orders.confirmed"), ["completed"]=meter.CreateCounter<long>("orders.completed"), ["cancelled"]=meter.CreateCounter<long>("orders.cancelled") };
        duration=meter.CreateHistogram<double>("orders.operation.duration", "ms");
        meter.CreateObservableGauge("orders.operations.active",()=>Interlocked.Read(ref active),"{operation}");
    }
    public Operation Begin(string operation)
    {
        if(operation is not ("create" or "confirm" or "status" or "update" or "delete" or "add-item")) throw new ArgumentOutOfRangeException(nameof(operation));
        Interlocked.Increment(ref active); return new Operation(this,operation);
    }
    public sealed class Operation(OrderMetrics owner,string operation) : IDisposable
    {
        private readonly Stopwatch watch=Stopwatch.StartNew();
        private bool success, disposed;
        public void Success(string? counter=null, string? orderStatus=null)
        {
            if(success) return;
            if(counter is not null) { var status = orderStatus is "Draft" or "Submitted" or "Paid" or "Completed" or "Cancelled" ? orderStatus : "unknown"; owner.counters[counter].Add(1,new KeyValuePair<string,object?>("order.status",status)); }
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
