using Grpc.Core;
using Grpc.Health.V1;
using Grpc.Net.ClientFactory;
using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace Platform.Aggregator.HealthChecks;
public abstract class DownstreamHealthCheck(GrpcClientFactory factory, ILogger logger,string name) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,CancellationToken ct=default)
    {
        try
        {
            var client=factory.CreateClient<Health.HealthClient>(name);
            var reply=await client.CheckAsync(new HealthCheckRequest(),deadline:DateTime.UtcNow.AddSeconds(2),cancellationToken:ct);
            if(reply.Status==HealthCheckResponse.Types.ServingStatus.Serving) return HealthCheckResult.Healthy();
        }
        catch(RpcException ex) when(!ct.IsCancellationRequested) { logger.LogWarning("Health check {DownstreamService} {Status}",name,ex.StatusCode); }
        return new HealthCheckResult(context.Registration.FailureStatus,"Downstream unavailable");
    }
}
public sealed class OrdersHealthCheck(GrpcClientFactory factory,ILogger<OrdersHealthCheck> logger) : DownstreamHealthCheck(factory,logger,"orders-health") { }
public sealed class CatalogHealthCheck(GrpcClientFactory factory,ILogger<CatalogHealthCheck> logger) : DownstreamHealthCheck(factory,logger,"catalog-health") { }
public sealed class ReviewsHealthCheck(GrpcClientFactory factory,ILogger<ReviewsHealthCheck> logger) : DownstreamHealthCheck(factory,logger,"reviews-health") { }
