using InsuranceEIS.Domain.Models;

namespace InsuranceEIS.Application.Interfaces;

public interface IParentCompanyService
{
    Task<PolicyDetails?> GetPolicyDetailsAsync(string policyNumber, CancellationToken cancellationToken = default);
    Task<CustomerInfo?> GetCustomerInfoAsync(string customerId, CancellationToken cancellationToken = default);
    Task<CoverageData?> GetCoverageDataAsync(string coverageId, CancellationToken cancellationToken = default);
    Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default);
}
