using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Infrastructure;
namespace Reviews.WebApi.HealthChecks;
public sealed class MongoReadiness(IMongoClient client, MongoDbContext context) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext health, CancellationToken ct = default)
    {
        await client.GetDatabase(context.Database.DatabaseNamespace.DatabaseName).RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: ct);
        return HealthCheckResult.Healthy();
    }
}
