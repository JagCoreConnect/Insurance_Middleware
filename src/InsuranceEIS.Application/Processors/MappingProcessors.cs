using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

/// <summary>
/// Generic mapping processor for all feed types
/// </summary>
public class GenericMappingProcessor : IMappingProcessor
{
    private readonly IMappingService _mappingService;
    private readonly ILogger<GenericMappingProcessor> _logger;

    public GenericMappingProcessor(
        IMappingService mappingService,
        ILogger<GenericMappingProcessor> logger)
    {
        _mappingService = mappingService;
        _logger = logger;
    }

    public async Task<ProcessorResult<object>> ProcessAsync(
        EnrichedFeedData input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing mapping for feed type {FeedType}", feedType);

        try
        {
            var mappedData = await _mappingService.MapToEISFormatAsync(input, feedType, cancellationToken);

            return new ProcessorResult<object>
            {
                IsSuccess = true,
                Data = mappedData
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Mapping failed for feed type {FeedType}", feedType);
            return new ProcessorResult<object>
            {
                IsSuccess = false,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public bool SupportsType(FeedType feedType) => true; // Supports all types
}
