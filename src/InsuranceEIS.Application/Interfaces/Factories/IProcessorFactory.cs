using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Application.Interfaces.Factories;

/// <summary>
/// Factory for creating feed-specific processors
/// </summary>
public interface IProcessorFactory
{
    /// <summary>
    /// Get validation processor for feed type
    /// </summary>
    IValidationProcessor GetValidationProcessor(FeedType feedType);

    /// <summary>
    /// Get enrichment processor for feed type
    /// </summary>
    IEnrichmentProcessor GetEnrichmentProcessor(FeedType feedType);

    /// <summary>
    /// Get mapping processor for feed type
    /// </summary>
    IMappingProcessor GetMappingProcessor(FeedType feedType);

    /// <summary>
    /// Get execution processor for feed type
    /// </summary>
    IExecutionProcessor GetExecutionProcessor(FeedType feedType);

    /// <summary>
    /// Register a custom processor
    /// </summary>
    void Register<TProcessor>(FeedType feedType, TProcessor processor) where TProcessor : class;
}
