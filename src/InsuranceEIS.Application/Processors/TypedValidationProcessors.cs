using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models.Billable;
using InsuranceEIS.Domain.Models.Feeds;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

// ============================================================================
// Strongly-Typed Validation Processors
// These processors parse XML directly to strongly-typed models
// ============================================================================

/// <summary>
/// Strongly-typed policy feed validator
/// </summary>
public class PolicyTypedValidationProcessor : ITypedValidationProcessor<PolicyFeedModel>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<PolicyTypedValidationProcessor> _logger;

    public PolicyTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<PolicyTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<PolicyFeedModel>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed policy validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<PolicyFeedModel>(
            input, FeedType.Policy, cancellationToken);

        return new ProcessorResult<PolicyFeedModel>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Policy;
}

/// <summary>
/// Strongly-typed billing feed validator
/// </summary>
public class BillingTypedValidationProcessor : ITypedValidationProcessor<BillingFeedModel>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<BillingTypedValidationProcessor> _logger;

    public BillingTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<BillingTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<BillingFeedModel>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed billing validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<BillingFeedModel>(
            input, FeedType.Billing, cancellationToken);

        return new ProcessorResult<BillingFeedModel>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Billing;
}

/// <summary>
/// Strongly-typed claims feed validator
/// </summary>
public class ClaimsTypedValidationProcessor : ITypedValidationProcessor<ClaimsFeedModel>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<ClaimsTypedValidationProcessor> _logger;

    public ClaimsTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<ClaimsTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<ClaimsFeedModel>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed claims validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<ClaimsFeedModel>(
            input, FeedType.Claims, cancellationToken);

        return new ProcessorResult<ClaimsFeedModel>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Claims;
}

/// <summary>
/// Strongly-typed payment feed validator
/// </summary>
public class PaymentTypedValidationProcessor : ITypedValidationProcessor<PaymentFeedModel>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<PaymentTypedValidationProcessor> _logger;

    public PaymentTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<PaymentTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<PaymentFeedModel>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed payment validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<PaymentFeedModel>(
            input, FeedType.Payment, cancellationToken);

        return new ProcessorResult<PaymentFeedModel>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Payment;
}

/// <summary>
/// Strongly-typed endorsement feed validator
/// </summary>
public class EndorsementTypedValidationProcessor : ITypedValidationProcessor<EndorsementFeedModel>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<EndorsementTypedValidationProcessor> _logger;

    public EndorsementTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<EndorsementTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<EndorsementFeedModel>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed endorsement validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<EndorsementFeedModel>(
            input, FeedType.Endorsement, cancellationToken);

        return new ProcessorResult<EndorsementFeedModel>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Endorsement;
}

/// <summary>
/// Strongly-typed cancellation feed validator
/// </summary>
public class CancellationTypedValidationProcessor : ITypedValidationProcessor<CancellationFeedModel>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<CancellationTypedValidationProcessor> _logger;

    public CancellationTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<CancellationTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<CancellationFeedModel>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed cancellation validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<CancellationFeedModel>(
            input, FeedType.Cancellation, cancellationToken);

        return new ProcessorResult<CancellationFeedModel>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Cancellation;
}

/// <summary>
/// Strongly-typed renewal feed validator
/// </summary>
public class RenewalTypedValidationProcessor : ITypedValidationProcessor<RenewalFeedModel>
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<RenewalTypedValidationProcessor> _logger;

    public RenewalTypedValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<RenewalTypedValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<RenewalFeedModel>> ProcessAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing strongly-typed renewal validation");

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync<RenewalFeedModel>(
            input, FeedType.Renewal, cancellationToken);

        return new ProcessorResult<RenewalFeedModel>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Renewal;
}

/// <summary>
/// Strongly-typed billable feed validator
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
