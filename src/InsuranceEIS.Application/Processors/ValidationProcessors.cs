using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

/// <summary>
/// Generic policy feed validator
/// </summary>
public class PolicyValidationProcessor : IValidationProcessor
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<PolicyValidationProcessor> _logger;

    public PolicyValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<PolicyValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(
        string input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing policy validation for feed type {FeedType}", feedType);

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(input, feedType, cancellationToken);

        return new ProcessorResult<Dictionary<string, object>>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Policy;
}

/// <summary>
/// Generic billing feed validator
/// </summary>
public class BillingValidationProcessor : IValidationProcessor
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<BillingValidationProcessor> _logger;

    public BillingValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<BillingValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(
        string input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing billing validation for feed type {FeedType}", feedType);

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(input, feedType, cancellationToken);

        return new ProcessorResult<Dictionary<string, object>>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Billing;
}

/// <summary>
/// Generic claims feed validator
/// </summary>
public class ClaimsValidationProcessor : IValidationProcessor
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<ClaimsValidationProcessor> _logger;

    public ClaimsValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<ClaimsValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(
        string input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing claims validation for feed type {FeedType}", feedType);

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(input, feedType, cancellationToken);

        return new ProcessorResult<Dictionary<string, object>>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Claims;
}
