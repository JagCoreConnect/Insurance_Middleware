using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

/// <summary>
/// Generic enrichment processor for all feed types
/// </summary>
public class GenericEnrichmentProcessor : IEnrichmentProcessor
{
    private readonly IDataEnrichmentService _enrichmentService;
    private readonly ILogger<GenericEnrichmentProcessor> _logger;

    public GenericEnrichmentProcessor(
        IDataEnrichmentService enrichmentService,
        ILogger<GenericEnrichmentProcessor> logger)
    {
        _enrichmentService = enrichmentService;
        _logger = logger;
    }

    public async Task<ProcessorResult<EnrichedFeedData>> ProcessAsync(
        Dictionary<string, object> input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing enrichment for feed type {FeedType}", feedType);

        try
        {
            var feedIdentifier = input.TryGetValue("FeedIdentifier", out var id)
                ? id.ToString() ?? Guid.NewGuid().ToString()
                : Guid.NewGuid().ToString();

            var enrichedData = await _enrichmentService.EnrichAsync(feedIdentifier, input, cancellationToken);
            var isValid = await _enrichmentService.ValidateEnrichedDataAsync(enrichedData, cancellationToken);

            return new ProcessorResult<EnrichedFeedData>
            {
                IsSuccess = isValid,
                Data = enrichedData,
                Warnings = isValid ? new List<string>() : new List<string> { "Enrichment validation failed" }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Enrichment failed for feed type {FeedType}", feedType);
            return new ProcessorResult<EnrichedFeedData>
            {
                IsSuccess = false,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public bool SupportsType(FeedType feedType) => true; // Supports all types
}
