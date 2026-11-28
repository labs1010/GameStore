using Microsoft.Extensions.Diagnostics.HealthChecks;
using Platform.ServiceDefaults;
namespace Orders.Api.HealthChecks;
public sealed class RedisCacheHealthCheck(OptionalRedis redis) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
        => new RedisReadiness(redis).CheckHealthAsync(context, ct);
}
