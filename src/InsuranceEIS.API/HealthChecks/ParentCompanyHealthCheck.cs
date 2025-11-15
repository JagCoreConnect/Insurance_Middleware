using InsuranceEIS.Application.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace InsuranceEIS.API;

public class ParentCompanyHealthCheck : IHealthCheck
{
    private readonly IParentCompanyService _parentCompanyService;

    public ParentCompanyHealthCheck(IParentCompanyService parentCompanyService)
    {
        _parentCompanyService = parentCompanyService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var isHealthy = await _parentCompanyService.HealthCheckAsync(cancellationToken);

            return isHealthy
                ? HealthCheckResult.Healthy("Parent Company SDK is healthy")
                : HealthCheckResult.Unhealthy("Parent Company SDK health check failed");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Parent Company SDK health check threw exception", ex);
        }
    }
}
