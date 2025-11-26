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
            // Build flattened key index for O(1) lookups instead of O(N) iterations
            // This optimizes performance when dealing with many fields
            var keyLookup = BuildKeyLookupIndex(parsedData);

            var enrichmentTasks = new List<Task>();

            if (TryGetValueOptimized(parsedData, keyLookup, "PolicyNumber", out var policyNumber))
            {
                enrichmentTasks.Add(EnrichPolicyDataAsync(enrichedData, policyNumber, cancellationToken));
            }

            if (TryGetValueOptimized(parsedData, keyLookup, "CustomerId", out var customerId))
            {
                enrichmentTasks.Add(EnrichCustomerDataAsync(enrichedData, customerId, cancellationToken));
            }

            if (TryGetValueOptimized(parsedData, keyLookup, "CoverageId", out var coverageId))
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

    /// <summary>
    /// Build a flattened key lookup index for O(1) field lookups
    /// Maps short field names to their full paths in the dictionary
    /// Example: "PolicyNumber" -> "Feed.Policy.PolicyNumber"
    /// </summary>
    private Dictionary<string, string> BuildKeyLookupIndex(Dictionary<string, object> data)
    {
        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in data.Keys)
        {
            // Extract the last segment of the key path
            // Example: "Feed.Policy.PolicyNumber" -> "PolicyNumber"
            var segments = key.Split('.');
            var lastSegment = segments[^1].Split('@')[0]; // Also handle attributes

            // Map short name to full path (if not already mapped)
            if (!lookup.ContainsKey(lastSegment))
            {
                lookup[lastSegment] = key;
            }
        }

        return lookup;
    }

    /// <summary>
    /// Optimized field lookup using flattened key index
    /// O(1) complexity instead of O(N) iteration
    /// </summary>
    private bool TryGetValueOptimized(
        Dictionary<string, object> data,
        Dictionary<string, string> keyLookup,
        string key,
        out string value)
    {
        value = string.Empty;

        // First try direct lookup
        if (data.TryGetValue(key, out var obj) && obj != null)
        {
            value = obj.ToString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(value);
        }

        // Then use the flattened index for O(1) lookup instead of O(N) loop
        if (keyLookup.TryGetValue(key, out var fullPath) &&
            data.TryGetValue(fullPath, out var objFromFullPath) &&
            objFromFullPath != null)
        {
            value = objFromFullPath.ToString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(value);
        }

        return false;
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
