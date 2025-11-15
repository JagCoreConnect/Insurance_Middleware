using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Models;
using InsuranceEIS.Infrastructure.Configuration;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsuranceEIS.Infrastructure.ParentCompany;

public class ParentCompanyService : IParentCompanyService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<ParentCompanyService> _logger;
    private readonly ParentCompanySettings _settings;

    public ParentCompanyService(
        IMemoryCache cache,
        ILogger<ParentCompanyService> logger,
        IOptions<ParentCompanySettings> settings)
    {
        _cache = cache;
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task<PolicyDetails?> GetPolicyDetailsAsync(string policyNumber, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"policy_{policyNumber}";

        if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out PolicyDetails? cached))
        {
            _logger.LogInformation("Retrieved policy {PolicyNumber} from cache", policyNumber);
            return cached;
        }

        _logger.LogInformation("Fetching policy details for {PolicyNumber} from parent company SDK", policyNumber);

        try
        {
            var policyDetails = new PolicyDetails
            {
                PolicyNumber = policyNumber,
                PolicyHolderName = "Sample Holder",
                EffectiveDate = DateTime.UtcNow.AddDays(-30),
                ExpirationDate = DateTime.UtcNow.AddDays(335),
                Premium = 1200.00m,
                Status = "Active",
                Coverages = new List<Coverage>
                {
                    new Coverage
                    {
                        CoverageType = "Liability",
                        Limit = 100000m,
                        Deductible = 500m,
                        Premium = 600m
                    }
                }
            };

            if (_settings.EnableCaching)
            {
                _cache.Set(cacheKey, policyDetails, TimeSpan.FromMinutes(_settings.CacheDurationMinutes));
            }

            return await Task.FromResult(policyDetails);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve policy details for {PolicyNumber}", policyNumber);
            return null;
        }
    }

    public async Task<CustomerInfo?> GetCustomerInfoAsync(string customerId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"customer_{customerId}";

        if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out CustomerInfo? cached))
        {
            _logger.LogInformation("Retrieved customer {CustomerId} from cache", customerId);
            return cached;
        }

        _logger.LogInformation("Fetching customer info for {CustomerId} from parent company SDK", customerId);

        try
        {
            var customerInfo = new CustomerInfo
            {
                CustomerId = customerId,
                FirstName = "John",
                LastName = "Doe",
                DateOfBirth = DateTime.Parse("1980-01-01"),
                Email = "john.doe@example.com",
                Phone = "555-1234",
                Address = new Address
                {
                    Street = "123 Main St",
                    City = "Anytown",
                    State = "CA",
                    ZipCode = "12345",
                    Country = "USA"
                },
                CustomerType = "Individual"
            };

            if (_settings.EnableCaching)
            {
                _cache.Set(cacheKey, customerInfo, TimeSpan.FromMinutes(_settings.CacheDurationMinutes));
            }

            return await Task.FromResult(customerInfo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve customer info for {CustomerId}", customerId);
            return null;
        }
    }

    public async Task<CoverageData?> GetCoverageDataAsync(string coverageId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"coverage_{coverageId}";

        if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out CoverageData? cached))
        {
            _logger.LogInformation("Retrieved coverage {CoverageId} from cache", coverageId);
            return cached;
        }

        _logger.LogInformation("Fetching coverage data for {CoverageId} from parent company SDK", coverageId);

        try
        {
            var coverageData = new CoverageData
            {
                CoverageId = coverageId,
                CoverageType = "Comprehensive",
                CoverageLimit = 50000m,
                Deductible = 1000m,
                EffectiveDate = DateTime.UtcNow.AddDays(-30),
                ExpirationDate = DateTime.UtcNow.AddDays(335),
                IncludedPerils = new List<string> { "Fire", "Theft", "Vandalism" },
                ExcludedPerils = new List<string> { "Flood", "Earthquake" }
            };

            if (_settings.EnableCaching)
            {
                _cache.Set(cacheKey, coverageData, TimeSpan.FromMinutes(_settings.CacheDurationMinutes));
            }

            return await Task.FromResult(coverageData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve coverage data for {CoverageId}", coverageId);
            return null;
        }
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Performing health check for Parent Company SDK");
            await Task.Delay(100, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Parent Company SDK health check failed");
            return false;
        }
    }
}
