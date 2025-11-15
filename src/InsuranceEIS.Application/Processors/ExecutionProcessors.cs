using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

/// <summary>
/// Generic execution processor for all feed types
/// </summary>
public class GenericExecutionProcessor : IExecutionProcessor
{
    private readonly IEISIntegrationService _eisService;
    private readonly ILogger<GenericExecutionProcessor> _logger;

    public GenericExecutionProcessor(
        IEISIntegrationService eisService,
        ILogger<GenericExecutionProcessor> logger)
    {
        _eisService = eisService;
        _logger = logger;
    }

    public async Task<ProcessorResult<string>> ProcessAsync(
        object input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing execution for feed type {FeedType}", feedType);

        try
        {
            var (isSuccessful, response, errorMessage) = await _eisService.ExecuteAsync(input, feedType, cancellationToken);

            return new ProcessorResult<string>
            {
                IsSuccess = isSuccessful,
                Data = response,
                Errors = isSuccessful ? new List<string>() : new List<string> { errorMessage ?? "Unknown error" }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Execution failed for feed type {FeedType}", feedType);
            return new ProcessorResult<string>
            {
                IsSuccess = false,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public bool SupportsType(FeedType feedType) => true; // Supports all types
}
