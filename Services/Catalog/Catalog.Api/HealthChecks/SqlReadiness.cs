using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace Catalog.Api.HealthChecks;
public sealed class SqlReadiness(IConfiguration config) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        await using var connection = new SqlConnection(config.GetConnectionString("CatalogDb"));
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand("SELECT 1; SELECT TOP (0) 1 FROM dbo.Games", connection) { CommandTimeout = 4 };
        await command.ExecuteNonQueryAsync(ct);
        return HealthCheckResult.Healthy();
    }
}
