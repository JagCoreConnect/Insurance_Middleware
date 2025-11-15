using InsuranceEIS.Application.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace InsuranceEIS.API;

public class EISHealthCheck : IHealthCheck
{
    private readonly IEISIntegrationService _eisService;

    public EISHealthCheck(IEISIntegrationService eisService)
    {
        _eisService = eisService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var isHealthy = await _eisService.HealthCheckAsync(cancellationToken);

            return isHealthy
                ? HealthCheckResult.Healthy("EIS integration is healthy")
                : HealthCheckResult.Unhealthy("EIS integration health check failed");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("EIS integration health check threw exception", ex);
        }
    }
}
