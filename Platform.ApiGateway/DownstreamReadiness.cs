using Microsoft.Extensions.Diagnostics.HealthChecks;
public sealed class DownstreamReadiness(IHttpClientFactory factory):IHealthCheck{
 public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,CancellationToken ct=default){using var client=factory.CreateClient("gateway-readiness");try{foreach(var service in new[]{"orders-api","catalog-api","reviews-api","aggregator","payments-api"}){using var response=await client.GetAsync("http://"+service+"/health/ready",ct);if(!response.IsSuccessStatusCode)return HealthCheckResult.Unhealthy(service+" unavailable");}return HealthCheckResult.Healthy();}catch(HttpRequestException){return HealthCheckResult.Unhealthy("Downstream unavailable");}}
}
