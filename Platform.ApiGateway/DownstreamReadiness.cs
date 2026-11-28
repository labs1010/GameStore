using Microsoft.Extensions.Diagnostics.HealthChecks;
public sealed class DownstreamReadiness(IHttpClientFactory factory, IConfiguration config):IHealthCheck
{
 public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,CancellationToken ct=default)
 {
  using var client=factory.CreateClient("gateway-readiness");
  var names=new List<string>{"orders-api","catalog-api","reviews-api","aggregator","payments-api"};
  if(config["Authentication:Mode"]=="Identity") names.Add("auth-api");
  var results=await Task.WhenAll(names.Select(async service=>{
   try { using var response=await client.GetAsync((service=="auth-api"?"https+http://":"http://")+service+"/health/ready",ct);return response.IsSuccessStatusCode?null:service; }
   catch(HttpRequestException){return service;}
   catch(OperationCanceledException) when(!ct.IsCancellationRequested){return service;}
  }));
  return results.Any(x=>x!=null)?HealthCheckResult.Unhealthy("Downstream unavailable"):HealthCheckResult.Healthy();
 }
}
