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
        if (context.RequireTransactions)
        {
            var hello = await context.Database.RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1), cancellationToken: ct);
            var replicaPrimary = hello.Contains("setName") && hello.GetValue("isWritablePrimary", false).AsBoolean;
            if (!replicaPrimary && hello.GetValue("msg", "").AsString != "isdbgrid")
                return HealthCheckResult.Unhealthy("MongoDB transaction-capable primary is not ready.");
        }
        return HealthCheckResult.Healthy();
    }
}
