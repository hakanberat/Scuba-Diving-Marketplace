using Dapper;
using DiveMarketplace.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DiveMarketplace.Services;

public sealed class DatabaseHealthCheck(SqlConnectionFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = factory.CreateConnection();
            await connection.OpenAsync(cancellationToken);
            var command = new CommandDefinition("SELECT 1", cancellationToken: cancellationToken);
            return await connection.ExecuteScalarAsync<int>(command) == 1
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database probe returned an unexpected result.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connectivity failed.", ex);
        }
    }
}
