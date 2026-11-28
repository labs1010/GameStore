using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;
namespace Platform.ServiceDefaults;
public sealed class OptionalRedis(IConfiguration config) : IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1);
    private IConnectionMultiplexer? connection;
    public bool Configured => !string.IsNullOrWhiteSpace(config.GetConnectionString("redis"));
    public async Task<IConnectionMultiplexer> ConnectAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (connection is not null) return connection;
            var options = ConfigurationOptions.Parse(config.GetConnectionString("redis")!);
            options.AbortOnConnectFail = false; options.ConnectTimeout = 1000; options.ConnectRetry = 0;
            options.AsyncTimeout = 1000; options.SyncTimeout = 1000; options.BacklogPolicy = BacklogPolicy.FailFast;
            connection = await ConnectionMultiplexer.ConnectAsync(options);
            return connection;
        }
        finally { gate.Release(); }
    }
    public async ValueTask DisposeAsync() { if (connection is not null) { await connection.CloseAsync(); connection.Dispose(); } gate.Dispose(); }
}
// Separate health connection: RedisCache owns/disposes its multiplexer; health owns its own.
public sealed class RedisReadiness(OptionalRedis redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        if (!redis.Configured) return HealthCheckResult.Degraded("Redis not configured");
        try { var c = await redis.ConnectAsync().WaitAsync(ct); await c.GetDatabase().PingAsync().WaitAsync(ct); return HealthCheckResult.Healthy(); }
        catch (Exception ex) when (ex is RedisException or TimeoutException) { return new HealthCheckResult(context.Registration.FailureStatus, "Redis unavailable"); }
    }
}
public static class OptionalRedisExtensions
{
    public static void AddOptionalRedis(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<OptionalRedis>();
        if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("redis")))
        {
            builder.AddRedisDistributedCache("redis", settings => { settings.DisableHealthChecks = true; settings.DisableAutoActivation = true; }, options =>
            {
                options.AbortOnConnectFail = false; options.ConnectTimeout = 1000; options.ConnectRetry = 0;
                options.AsyncTimeout = 1000; options.SyncTimeout = 1000; options.BacklogPolicy = BacklogPolicy.FailFast;
            });
        }
    }
}
