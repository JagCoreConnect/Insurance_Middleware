using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace InsuranceEIS.Application.Services;

public class DataEnrichmentService : IDataEnrichmentService
{
    private readonly IParentCompanyService _parentCompanyService;
    private readonly ILogger<DataEnrichmentService> _logger;

    public DataEnrichmentService(
        IParentCompanyService parentCompanyService,
        ILogger<DataEnrichmentService> logger)
    {
        _parentCompanyService = parentCompanyService;
        _logger = logger;
    }

    public async Task<EnrichedFeedData> EnrichAsync(
        string feedIdentifier,
        Dictionary<string, object> parsedData,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting enrichment for feed {FeedIdentifier}", feedIdentifier);

        var enrichedData = new EnrichedFeedData
        {
            FeedIdentifier = feedIdentifier,
            OriginalData = parsedData,
            EnrichedAt = DateTime.UtcNow
        };

        try
        {
            var enrichmentTasks = new List<Task>();

            if (TryGetValue(parsedData, "PolicyNumber", out var policyNumber))
            {
                enrichmentTasks.Add(EnrichPolicyDataAsync(enrichedData, policyNumber, cancellationToken));
            }

            if (TryGetValue(parsedData, "CustomerId", out var customerId))
            {
                enrichmentTasks.Add(EnrichCustomerDataAsync(enrichedData, customerId, cancellationToken));
            }

            if (TryGetValue(parsedData, "CoverageId", out var coverageId))
            {
                enrichmentTasks.Add(EnrichCoverageDataAsync(enrichedData, coverageId, cancellationToken));
            }

            await Task.WhenAll(enrichmentTasks);

            _logger.LogInformation(
                "Enrichment completed for feed {FeedIdentifier}. HasPolicy: {HasPolicy}, HasCustomer: {HasCustomer}",
                feedIdentifier, enrichedData.PolicyDetails != null, enrichedData.CustomerInfo != null);

            return enrichedData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Enrichment failed for feed {FeedIdentifier}", feedIdentifier);
            throw;
        }
    }

    public async Task<bool> ValidateEnrichedDataAsync(
        EnrichedFeedData enrichedData,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;

        if (enrichedData.PolicyDetails == null && enrichedData.OriginalData.ContainsKey("PolicyNumber"))
        {
            _logger.LogWarning("Policy data expected but not found for {FeedId}", enrichedData.FeedIdentifier);
            return false;
        }

        if (enrichedData.CustomerInfo == null && enrichedData.OriginalData.ContainsKey("CustomerId"))
        {
            _logger.LogWarning("Customer data expected but not found for {FeedId}", enrichedData.FeedIdentifier);
            return false;
        }

        return true;
    }

    private async Task EnrichPolicyDataAsync(
        EnrichedFeedData enrichedData,
        string policyNumber,
        CancellationToken cancellationToken)
    {
        try
        {
            var policyDetails = await _parentCompanyService.GetPolicyDetailsAsync(policyNumber, cancellationToken);
            if (policyDetails != null)
            {
                enrichedData.PolicyDetails = policyDetails;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enrich policy data for {PolicyNumber}", policyNumber);
        }
    }

    private async Task EnrichCustomerDataAsync(
        EnrichedFeedData enrichedData,
        string customerId,
        CancellationToken cancellationToken)
    {
        try
        {
            var customerInfo = await _parentCompanyService.GetCustomerInfoAsync(customerId, cancellationToken);
            if (customerInfo != null)
            {
                enrichedData.CustomerInfo = customerInfo;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enrich customer data for {CustomerId}", customerId);
        }
    }

    private async Task EnrichCoverageDataAsync(
        EnrichedFeedData enrichedData,
        string coverageId,
        CancellationToken cancellationToken)
    {
        try
        {
            var coverageData = await _parentCompanyService.GetCoverageDataAsync(coverageId, cancellationToken);
            if (coverageData != null)
            {
                enrichedData.CoverageData.Add(coverageData);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enrich coverage data for {CoverageId}", coverageId);
        }
    }

    private bool TryGetValue(Dictionary<string, object> data, string key, out string value)
    {
        value = string.Empty;

        if (data.TryGetValue(key, out var obj) && obj != null)
        {
            value = obj.ToString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(value);
        }

        foreach (var kvp in data)
        {
            if (kvp.Key.EndsWith($".{key}") || kvp.Key.Contains($".{key}."))
            {
                value = kvp.Value?.ToString() ?? string.Empty;
                return !string.IsNullOrWhiteSpace(value);
            }
        }

        return false;
    }
}
