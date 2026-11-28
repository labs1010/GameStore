using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using Reviews.Application;
using Reviews.Domain;
namespace Reviews.Infrastructure;
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        MongoMappings.Register(); services.Configure<MongoDbOptions>(config.GetSection("MongoDb"));
        services.PostConfigure<MongoDbOptions>(o => { o.ConnectionString = config.GetConnectionString("ReviewsDb") ?? config.GetConnectionString("ReviewsMongo") ?? o.ConnectionString; });
        services.AddSingleton<MongoDbContext>();
        services.AddScoped<IReviewRepository, ReviewRepository>(); services.AddScoped<IReviewQueries, ReviewQueries>();
        services.AddScoped<IDiscussionRepository, DiscussionRepository>(); services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddSingleton<IDataSeeder, DiscussionSeeder>(); services.AddSingleton<IDataSeeder, ReviewSeeder>(); services.AddSingleton<IDataSeeder, MessageSeeder>();
        services.AddSingleton<IndexCreationService>(); services.AddHostedService<IndexCreationService>(sp => sp.GetRequiredService<IndexCreationService>()); services.AddHealthChecks().AddCheck<MongoDbHealthCheck>("mongodb", timeout: TimeSpan.FromSeconds(5));
        return services;
    }
}
public sealed class MongoDbHealthCheck(MongoDbContext context) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext health, CancellationToken cancellationToken = default)
    {
        try { await context.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken); return HealthCheckResult.Healthy(); }
        catch (Exception) when (!cancellationToken.IsCancellationRequested) { return HealthCheckResult.Unhealthy("MongoDB unavailable."); }
    }
}
