using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Platform.Caching;
namespace Platform.ServiceDefaults;
public static class Lab06Extensions
{
    public static void AddLab06Cache(this WebApplicationBuilder builder, Func<IServiceProvider, bool, TwoLevelCache>? factory = null)
    {
        // The shared DI memory cache is unrestricted for third-party users; TwoLevelCache owns a sized cache.
        builder.Services.AddMemoryCache();
        builder.Services.AddOptions<MemoryCacheOptions>("GameStoreLocal").Configure(o =>
        {
            o.SizeLimit = 10_000;
            o.CompactionPercentage = 0.25;
            o.TrackStatistics = true;
        });
        builder.Services.AddMetrics();
        builder.Services.AddSingleton<CacheMetrics>();
        builder.Services.AddHostedService<CacheInvalidationRetry>();
        builder.Services.AddSingleton(sp => factory is not null ? factory(sp,builder.Configuration.GetValue("Lab06:CacheEnabled",true)) : new TwoLevelCache(sp.GetRequiredService<CacheMetrics>(),sp.GetRequiredService<ILogger<TwoLevelCache>>(),sp.GetService<IDistributedCache>(),builder.Configuration.GetValue("Lab06:CacheEnabled",true), localOptions: sp.GetRequiredService<IOptionsMonitor<MemoryCacheOptions>>().Get("GameStoreLocal")));
    }
    public static void MapCacheDiagnostics(this WebApplication app)
    {
        if (app.Environment.EnvironmentName == "Development")
        {
            app.MapGet("/health/cache", (TwoLevelCache cache) => cache.Statistics);
            app.MapPost("/health/cache/reset/{scope}", async (string scope, TwoLevelCache cache) =>
            {
                if (scope is not ("catalog" or "orders" or "reviews" or "aggregator")) return Microsoft.AspNetCore.Http.Results.BadRequest();
                await cache.InvalidateAsync(scope,"Development benchmark reset");
                return Microsoft.AspNetCore.Http.Results.Ok(cache.Statistics);
            });
        }
    }
}
