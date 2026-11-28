using Grpc.Core;
using Grpc.Net.Client.Configuration;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.CircuitBreaker;
using Polly.Timeout;
namespace Platform.Aggregator.Resilience;
public sealed record ClientPolicy(string Name, int Retries, double FailureRatio, int MinimumThroughput, int AttemptSeconds, int TotalSeconds, int GrpcAttempts, int GrpcSeconds)
{
    public static readonly ClientPolicy Orders = new("orders-api",3,.3,10,3,20,4,12);
    public static readonly ClientPolicy Catalog = new("catalog-api",5,.3,10,3,40,4,15);
    public static readonly ClientPolicy Reviews = new("reviews-api",1,.7,5,2,5,2,4);
    public void ConfigureHttp(HttpStandardResilienceOptions o)
    {
        o.Retry.MaxRetryAttempts=Retries; o.Retry.Delay=TimeSpan.FromMilliseconds(500);
        o.Retry.BackoffType=DelayBackoffType.Exponential; o.Retry.UseJitter=true; o.Retry.DisableForUnsafeHttpMethods();
        o.CircuitBreaker.FailureRatio=FailureRatio; o.CircuitBreaker.MinimumThroughput=MinimumThroughput;
        o.CircuitBreaker.SamplingDuration=TimeSpan.FromSeconds(30); o.CircuitBreaker.BreakDuration=TimeSpan.FromSeconds(15);
        o.AttemptTimeout.Timeout=TimeSpan.FromSeconds(AttemptSeconds); o.TotalRequestTimeout.Timeout=TimeSpan.FromSeconds(TotalSeconds);
    }
    public ServiceConfig GrpcConfig(string service, params string[] methods)
    {
        var methodConfig = new MethodConfig { RetryPolicy = new RetryPolicy { MaxAttempts=GrpcAttempts, InitialBackoff=TimeSpan.FromMilliseconds(500), MaxBackoff=TimeSpan.FromSeconds(4), BackoffMultiplier=2,
            RetryableStatusCodes = { StatusCode.Unavailable, StatusCode.ResourceExhausted } } };
        foreach(var method in methods) methodConfig.Names.Add(new MethodName { Service=service, Method=method });
        return new ServiceConfig { MethodConfigs = { methodConfig } };
    }
}
// Singleton: circuit state survives request scopes. Native gRPC retry handles attempts;
// the outer Polly circuit breaker measures the final logical RPC, not each transport attempt.
public sealed class GrpcResilience
{
    private readonly Dictionary<string, ResiliencePipeline> pipelines;
    private readonly IConfiguration config;
    public GrpcResilience(ILoggerFactory loggerFactory, IConfiguration config)
    {
        this.config=config;
        pipelines=new[] { ClientPolicy.Orders, ClientPolicy.Catalog, ClientPolicy.Reviews }.ToDictionary(p=>p.Name,p=>Build(p,loggerFactory));
    }
    public static bool IsTransient(RpcException ex) => ex.StatusCode is StatusCode.Unavailable or StatusCode.ResourceExhausted or StatusCode.DeadlineExceeded;
    public static ResiliencePipeline Build(ClientPolicy p, ILoggerFactory logs, TimeSpan? breakDuration=null, int? minimumThroughput=null)
    {
        var logger=logs.CreateLogger("Polly.Grpc."+p.Name);
        return new ResiliencePipelineBuilder { Name=p.Name+"-grpc" }.ConfigureTelemetry(logs)
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions {
                ShouldHandle=new PredicateBuilder().Handle<RpcException>(IsTransient).Handle<TimeoutRejectedException>(),
                FailureRatio=p.FailureRatio, MinimumThroughput=minimumThroughput??p.MinimumThroughput, SamplingDuration=TimeSpan.FromSeconds(30), BreakDuration=breakDuration??TimeSpan.FromSeconds(15),
                OnOpened=args=>{logger.LogError("OnCircuitOpened {DownstreamService} {BreakDuration}",p.Name,args.BreakDuration);return ValueTask.CompletedTask;},
                OnHalfOpened=_=>{logger.LogInformation("OnCircuitHalfOpened {DownstreamService}",p.Name);return ValueTask.CompletedTask;},
                OnClosed=_=>{logger.LogInformation("OnCircuitClosed {DownstreamService}",p.Name);return ValueTask.CompletedTask;}
            }).Build();
    }
    public DateTime Deadline(ClientPolicy p) => DateTime.UtcNow.AddSeconds(Math.Clamp(config.GetValue("Lab07:GrpcDeadline:"+p.Name,p.GrpcSeconds),1,60));
    public async Task<T> Run<T>(ClientPolicy p, Func<CancellationToken,Task<T>> action,CancellationToken ct)
        => await pipelines[p.Name].ExecuteAsync(async token=>await action(token),ct);
}
