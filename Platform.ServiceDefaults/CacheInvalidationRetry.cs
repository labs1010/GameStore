using Microsoft.Extensions.Hosting;
using Platform.Caching;
namespace Platform.ServiceDefaults;
public sealed class CacheInvalidationRetry(TwoLevelCache cache) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(5));
        while(await timer.WaitForNextTickAsync(stoppingToken)) await cache.RetryPendingAsync(stoppingToken);
    }
}
