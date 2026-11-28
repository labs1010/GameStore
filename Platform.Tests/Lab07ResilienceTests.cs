using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Platform.Aggregator.Resilience;
using Platform.ServiceDefaults;
using Polly;
using Polly.CircuitBreaker;
using Xunit;
namespace Platform.Tests;
public sealed class Lab07ResilienceTests
{
    [Fact] public void NativeRetryOnlyForNamedReadMethods()
    {
        var method=Assert.Single(ClientPolicy.Orders.GrpcConfig("gamestore.orders.v1.OrdersService","GetOrder").MethodConfigs);
        Assert.Equal("GetOrder",Assert.Single(method.Names).Method);
        Assert.Equal(4,method.RetryPolicy!.MaxAttempts);
        Assert.Contains(StatusCode.Unavailable,method.RetryPolicy.RetryableStatusCodes);
        Assert.Contains(StatusCode.ResourceExhausted,method.RetryPolicy.RetryableStatusCodes);
        Assert.DoesNotContain(StatusCode.NotFound,method.RetryPolicy.RetryableStatusCodes);
        Assert.DoesNotContain(StatusCode.DeadlineExceeded,method.RetryPolicy.RetryableStatusCodes);
    }
    [Fact] public void DifferentPoliciesAndValidTimeouts()
    {
        var c=new HttpStandardResilienceOptions();var r=new HttpStandardResilienceOptions();
        ClientPolicy.Catalog.ConfigureHttp(c);ClientPolicy.Reviews.ConfigureHttp(r);
        Assert.Equal(5,c.Retry.MaxRetryAttempts);Assert.Equal(1,r.Retry.MaxRetryAttempts);
        Assert.True(c.CircuitBreaker.FailureRatio<r.CircuitBreaker.FailureRatio);
        Assert.True(c.CircuitBreaker.SamplingDuration>=2*c.AttemptTimeout.Timeout);
        Assert.True(r.TotalRequestTimeout.Timeout>r.AttemptTimeout.Timeout);
    }
    [Fact] public async Task CircuitOpensFailsFastAndRecovers()
    {
        var pipeline=GrpcResilience.Build(ClientPolicy.Reviews,NullLoggerFactory.Instance,TimeSpan.FromMilliseconds(500),2);
        int calls=0;
        for(int i=0;i<2;i++) await Assert.ThrowsAsync<RpcException>(async()=>{await pipeline.ExecuteAsync<int>(_=>{calls++;return ValueTask.FromException<int>(new RpcException(new Status(StatusCode.Unavailable,"test")));});});
        await Assert.ThrowsAnyAsync<BrokenCircuitException>(async()=>{await pipeline.ExecuteAsync<int>(_=>{calls++;return ValueTask.FromResult(1);});});
        Assert.Equal(2,calls);
        await Task.Delay(750);
        Assert.Equal(42,await pipeline.ExecuteAsync<int>(_=>{calls++;return ValueTask.FromResult(42);}));
        Assert.Equal(42,await pipeline.ExecuteAsync<int>(_=>ValueTask.FromResult(42)));
        Assert.Equal(3,calls);
    }
    [Fact] public async Task NotFoundDoesNotOpenCircuit()
    {
        var pipeline=GrpcResilience.Build(ClientPolicy.Orders,NullLoggerFactory.Instance,minimumThroughput:2);
        for(int i=0;i<4;i++) await Assert.ThrowsAsync<RpcException>(async()=>{await pipeline.ExecuteAsync<int>(_=>ValueTask.FromException<int>(new RpcException(new Status(StatusCode.NotFound,"test")));});
        Assert.Equal(9,await pipeline.ExecuteAsync<int>(_=>ValueTask.FromResult(9)));
    }
    [Fact] public async Task MissingRedisDegradesWithoutNetwork()
    {
        await using var redis=new OptionalRedis(new ConfigurationBuilder().Build());
        var check=new RedisReadiness(redis);
        Assert.Equal(HealthStatus.Degraded,(await check.CheckHealthAsync(new HealthCheckContext())).Status);
        Assert.Equal(200,Platform.ServiceDefaults.Extensions.Options("ready").ResultStatusCodes[HealthStatus.Degraded]);
        Assert.Equal(503,Platform.ServiceDefaults.Extensions.Options("ready").ResultStatusCodes[HealthStatus.Unhealthy]);
    }
    [Fact] public void LivenessDoesNotSelectDatabase()
    {
        var registration=new HealthCheckRegistration("db",_=>throw new InvalidOperationException(),HealthStatus.Unhealthy,new[]{"ready","database"});
        Assert.False(Platform.ServiceDefaults.Extensions.Options("live").Predicate!(registration));
        Assert.True(Platform.ServiceDefaults.Extensions.Options("ready").Predicate!(registration));
    }
}
