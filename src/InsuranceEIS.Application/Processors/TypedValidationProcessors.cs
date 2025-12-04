using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models.Billable;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

// ============================================================================
// Strongly-Typed Validation Processor
// Parses XML directly to strongly-typed BillableFeed model from Parentcompany
// ============================================================================

/// <summary>
/// Strongly-typed billable feed validator for Parentcompany feeds
/// </summary>
public class BillableTypedValidationProcessor : ITypedValidationProcessor<BillableFeed>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<BillableTypedValidationProcessor> _logger;

    public BillableTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<BillableTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<BillableFeed>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed billable feed validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<BillableFeed>(
            input, FeedType.Billable, cancellationToken);

        return new ProcessorResult<BillableFeed>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Billable;
}
