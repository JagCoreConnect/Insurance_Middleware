using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models.Feeds;

namespace InsuranceEIS.Application.Interfaces.Processors;

/// <summary>
/// Base interface for all feed processors
/// </summary>
public interface IFeedProcessor<TInput, TOutput>
{
    /// <summary>
    /// Process the feed data
    /// </summary>
    Task<ProcessorResult<TOutput>> ProcessAsync(TInput input, FeedType feedType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validate if this processor can handle the feed type
    /// </summary>
    bool SupportsType(FeedType feedType);
}

/// <summary>
/// Base interface for strongly-typed feed processors
/// </summary>
public interface ITypedFeedProcessor<TFeedModel, TOutput> where TFeedModel : class, IFeedModel
{
    /// <summary>
    /// Process the strongly-typed feed data
    /// </summary>
    Task<ProcessorResult<TOutput>> ProcessAsync(TFeedModel input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validate if this processor can handle the feed type
    /// </summary>
    bool SupportsType(FeedType feedType);
}

/// <summary>
/// Result from a processor execution
/// </summary>
public class ProcessorResult<T>
{
    public bool IsSuccess { get; set; }
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public Dictionary<string, object> Metadata { get; set; } = new();
}

// ============================================================================
// Legacy Processor Interfaces (Dictionary-based)
// ============================================================================

/// <summary>
/// Validator processor (legacy - dictionary-based)
/// </summary>
public interface IValidationProcessor : IFeedProcessor<string, Dictionary<string, object>>
{
}

/// <summary>
/// Enrichment processor (legacy - dictionary-based)
/// </summary>
public interface IEnrichmentProcessor : IFeedProcessor<Dictionary<string, object>, Domain.Models.EnrichedFeedData>
{
}

/// <summary>
/// Mapping processor (legacy)
/// </summary>
public interface IMappingProcessor : IFeedProcessor<Domain.Models.EnrichedFeedData, object>
{
}

/// <summary>
/// Execution processor (legacy)
/// </summary>
public interface IExecutionProcessor : IFeedProcessor<object, string>
{
}

// ============================================================================
// Strongly-Typed Processor Interfaces
// ============================================================================

/// <summary>
/// Strongly-typed validation processor - parses XML to typed model
/// </summary>
/// <typeparam name="TFeedModel">The strongly-typed feed model</typeparam>
public interface ITypedValidationProcessor<TFeedModel> : ITypedFeedProcessor<string, TFeedModel>
    where TFeedModel : class, IFeedModel, new()
{
}

/// <summary>
/// Strongly-typed enrichment processor - enriches typed feed data
/// </summary>
/// <typeparam name="TFeedModel">The strongly-typed feed model</typeparam>
public interface ITypedEnrichmentProcessor<TFeedModel> : ITypedFeedProcessor<TFeedModel, Domain.Models.EnrichedFeedData>
    where TFeedModel : class, IFeedModel
{
}

/// <summary>
/// Strongly-typed mapping processor - maps enriched data to EIS format
/// </summary>
public interface ITypedMappingProcessor : ITypedFeedProcessor<Domain.Models.EnrichedFeedData, object>
{
}

/// <summary>
/// Strongly-typed execution processor - executes EIS integration
/// </summary>
public interface ITypedExecutionProcessor : ITypedFeedProcessor<object, string>
{
}
