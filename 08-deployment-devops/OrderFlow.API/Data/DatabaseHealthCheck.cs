using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OrderFlow.API.Data;

public sealed class DatabaseHealthCheck(OrderFlowDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Conexión a SQLite operativa.")
                : HealthCheckResult.Unhealthy("No se pudo conectar a SQLite.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Error verificando la base de datos.", ex);
        }
    }
}
