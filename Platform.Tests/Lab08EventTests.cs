using System.Diagnostics;
using System.Text.Json;
using Platform.EventBus;
using RabbitMQ.Client;
using Xunit;
namespace Platform.Tests;
public sealed class Lab08EventTests
{
    private const string V = "0000000000000001";
    public static IEnumerable<object[]> Contracts() => new object[][] { new object[]{ new GameCreatedEvent(1,"A",10,V) }, new object[]{ new GamePriceChangedEvent(1,"A",10,12,V) }, new object[]{ new GameRenamedEvent(1,"B",12,V) }, new object[]{ new GameDeletedEvent(1,"B",12,V) } };
    [Theory, MemberData(nameof(Contracts))]
    public void RoundTrip(GameEvent e)
    {
        var value = e with { CorrelationId = "lab08-test" };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value,value.GetType(),EventContracts.Options);
        Assert.Equal(value, EventContracts.ReadGame(value.GetType().Name,bytes));
    }
    [Fact] public void InvalidJsonRejected() => Assert.ThrowsAny<JsonException>(() => EventContracts.ReadGame(nameof(GameCreatedEvent),"{"u8));
    [Fact] public void MissingIdRejected() => Assert.ThrowsAny<JsonException>(() => EventContracts.ReadGame(nameof(GameCreatedEvent),"{}"u8));
    [Fact] public void UnsupportedSchemaRejected()
    {
        var e = new GameCreatedEvent(1,"A",10,V) { SchemaVersion=2 };
        Assert.ThrowsAny<JsonException>(() => EventContracts.ReadGame(nameof(GameCreatedEvent),JsonSerializer.SerializeToUtf8Bytes(e,EventContracts.Options)));
    }
    [Theory, InlineData(0,true,true),InlineData(2,true,true),InlineData(3,true,false),InlineData(0,false,false),InlineData(-1,true,false)]
    public void RetryBounded(int count,bool transient,bool expected) => Assert.Equal(expected,RetryPolicy.CanRetry(count,transient));
    [Fact] public void RetryHeaderPreservesCount() => Assert.Equal(2,RetryPolicy.ReadCount(new Dictionary<string,object?>{{"x-retry-count",2}}));
    [Fact] public void TraceContextRoundTrip()
    {
        using var a = new Activity("HTTP").SetIdFormat(ActivityIdFormat.W3C).Start();
        var properties = new BasicProperties(); TracePropagation.Inject(properties);
        var restored = TracePropagation.Extract(properties.Headers);
        Assert.Equal(a.TraceId,restored.ActivityContext.TraceId); Assert.Equal(a.SpanId,restored.ActivityContext.SpanId);
    }
    [Fact] public void VersionOrderAndRoutes()
    {
        Assert.True(EventContracts.ValidVersion(V)); Assert.False(EventContracts.ValidVersion("0000000000000000"));
        Assert.True(string.CompareOrdinal("000000000000000A",V)>0);
        Assert.Equal(("orders-events","order.status_changed"),EventContracts.Route(new OrderStatusChangedEvent(1,"Draft","Submitted")));
    }
}
