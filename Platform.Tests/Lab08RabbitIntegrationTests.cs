using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.EventBus;
using RabbitMQ.Client;
using Xunit;
namespace Platform.Tests;
public sealed class Lab08RabbitFactAttribute : FactAttribute
{
    public Lab08RabbitFactAttribute()
    { if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GAMESTORE_LAB08_TEST_AMQP"))) Skip="Provide an isolated RabbitMQ test vhost URI (gamestore-lab08-test)."; }
}
public sealed class Lab08RabbitIntegrationTests
{
    private sealed class TestConsumer(IConnection connection,IServiceScopeFactory scopes) : CatalogEventsConsumer(connection,scopes,NullLogger.Instance,Topology.OrdersQueue) { }
    private sealed class Handler(Guid recover,Guid fail) : IGameEventHandler
    {
        public ConcurrentDictionary<Guid,int> Calls {get;} = new();
        public Task HandleAsync(GameEvent e,CancellationToken ct)
        {
            var attempt=Calls.AddOrUpdate(e.EventId,1,(_,n)=>n+1);
            if(e.EventId==fail || (e.EventId==recover && attempt<3)) throw new TimeoutException("Test transient failure");
            return Task.CompletedTask;
        }
    }
    [Lab08RabbitFact]
    public async Task RealBrokerRetriesAndDeadLettersAreIsolated()
    {
        var uri=new Uri(Environment.GetEnvironmentVariable("GAMESTORE_LAB08_TEST_AMQP")!);
        Assert.Equal("/gamestore-lab08-test",uri.AbsolutePath); // never use application vhost
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(90)); var ct=deadline.Token;
        await using var connection=await new ConnectionFactory{Uri=uri}.CreateConnectionAsync(ct);
        await using var channel=await connection.CreateChannelAsync(RabbitMqEventPublisher.ConfirmOptions,ct);
        await Topology.DeclareTopologyAsync(channel,ct);
        async Task<uint> Count(string q) => (await channel.QueueDeclarePassiveAsync(q,ct)).MessageCount;
        var ordersDlq=await Count(Topology.OrdersQueue+".dlq"); var reviewsDlq=await Count(Topology.ReviewsQueue+".dlq");
        var recover=new GameCreatedEvent(111,"Retry",10,"0000000000000001") { CorrelationId="lab08-retry" };
        var fail=new GameCreatedEvent(112,"Fail",10,"0000000000000002") { CorrelationId="lab08-retry" };
        var handler=new Handler(recover.EventId,fail.EventId);
        await using var services=new ServiceCollection().AddSingleton<IGameEventHandler>(handler).BuildServiceProvider();
        using var consumer=new TestConsumer(connection,services.GetRequiredService<IServiceScopeFactory>());
        await consumer.StartAsync(ct);
        try
        {
            async Task Send(GameEvent e)
            {
                var props=new BasicProperties{Persistent=true,ContentType="application/json",Type=e.GetType().Name,MessageId=e.EventId.ToString(),Headers=new Dictionary<string,object?>{{"x-correlation-id",e.CorrelationId!},{"x-schema-version",1}}};
                await channel.BasicPublishAsync("",Topology.OrdersQueue,true,props,JsonSerializer.SerializeToUtf8Bytes(e,e.GetType(),EventContracts.Options),ct);
            }
            await Send(recover); await Send(fail);
            await channel.BasicPublishAsync("",Topology.OrdersQueue,true,new BasicProperties{Persistent=true,Type=nameof(GameCreatedEvent),MessageId=Guid.NewGuid().ToString()},"{broken"u8.ToArray(),ct);
            while (handler.Calls.GetValueOrDefault(recover.EventId)<3 || handler.Calls.GetValueOrDefault(fail.EventId)<4 || await Count(Topology.OrdersQueue+".dlq")<ordersDlq+2)
                await Task.Delay(200,ct);
            Assert.Equal(3,handler.Calls[recover.EventId]); Assert.Equal(4,handler.Calls[fail.EventId]);
            Assert.Equal(reviewsDlq,await Count(Topology.ReviewsQueue+".dlq"));
        }
        finally { using var stop=new CancellationTokenSource(TimeSpan.FromSeconds(10)); await consumer.StopAsync(stop.Token); }
    }
}
