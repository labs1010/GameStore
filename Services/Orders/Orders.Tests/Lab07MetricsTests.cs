using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Orders.Api.Metrics;
using Xunit;
namespace Orders.Tests;
public sealed class Lab07MetricsTests
{
    [Fact] public void CounterHistogramGaugeAndTags()
    {
        using var provider=new ServiceCollection().AddMetrics().BuildServiceProvider();
        var factory=provider.GetRequiredService<IMeterFactory>();
        var metrics=new OrderMetrics(factory);
        using var listener=new MeterListener();
        var integers=new List<(string Name,long Value)>();var outcomes=new List<string>();
        listener.InstrumentPublished=(i,l)=>{if(i.Meter.Name=="Orders.Api" && ReferenceEquals(i.Meter.Scope,factory))l.EnableMeasurementEvents(i);};
        listener.SetMeasurementEventCallback<long>((i,v,t,_)=>{integers.Add((i.Name,v));foreach(var tag in t)Assert.Contains(tag.Key,new[]{"operation","status","order.status"});});
        listener.SetMeasurementEventCallback<double>((i,v,t,_)=>{Assert.True(v>=0);foreach(var tag in t){Assert.Contains(tag.Key,new[]{"operation","status"});if(tag.Key=="status")outcomes.Add(tag.Value!.ToString()!);}});
        listener.Start();
        using(var operation=metrics.Begin("create")){listener.RecordObservableInstruments();operation.Success("created", "Draft");}
        using(metrics.Begin("create")){}
        listener.RecordObservableInstruments();
        Assert.Single(integers.Where(i=>i.Name=="orders.created" && i.Value==1));
        Assert.Contains(integers,i=>i.Name=="orders.operations.active" && i.Value==1);
        Assert.Contains(integers,i=>i.Name=="orders.operations.active" && i.Value==0);
        Assert.Contains("success",outcomes);Assert.Contains("failure",outcomes);
    }
}
