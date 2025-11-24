using InsuranceEIS.Domain.Enums;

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

/// <summary>
/// Validator processor
/// </summary>
public interface IValidationProcessor : IFeedProcessor<string, Dictionary<string, object>>
{
}

/// <summary>
/// Enrichment processor
/// </summary>
public interface IEnrichmentProcessor : IFeedProcessor<Dictionary<string, object>, Domain.Models.EnrichedFeedData>
{
}

/// <summary>
/// Mapping processor
/// </summary>
public interface IMappingProcessor : IFeedProcessor<Domain.Models.EnrichedFeedData, object>
{
}

/// <summary>
/// Execution processor
/// </summary>
public interface IExecutionProcessor : IFeedProcessor<object, string>
{
}
