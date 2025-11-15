using InsuranceEIS.Application.Interfaces.Factories;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Factories;

/// <summary>
/// Factory for creating feed-specific processors using strategy pattern
/// </summary>
public class ProcessorFactory : IProcessorFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ProcessorFactory> _logger;
    private readonly Dictionary<(Type ProcessorType, FeedType FeedType), object> _customProcessors = new();

    public ProcessorFactory(IServiceProvider serviceProvider, ILogger<ProcessorFactory> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public IValidationProcessor GetValidationProcessor(FeedType feedType)
    {
        // Check for custom registered processor
        if (_customProcessors.TryGetValue((typeof(IValidationProcessor), feedType), out var customProcessor))
        {
            return (IValidationProcessor)customProcessor;
        }

        // Get all registered validation processors
        var processors = _serviceProvider.GetServices<IValidationProcessor>();

        foreach (var processor in processors)
        {
            if (processor.SupportsType(feedType))
            {
                _logger.LogDebug("Using {ProcessorType} for feed type {FeedType}",
                    processor.GetType().Name, feedType);
                return processor;
            }
        }

        throw new NotSupportedException($"No validation processor found for feed type {feedType}");
    }

    public IEnrichmentProcessor GetEnrichmentProcessor(FeedType feedType)
    {
        if (_customProcessors.TryGetValue((typeof(IEnrichmentProcessor), feedType), out var customProcessor))
        {
            return (IEnrichmentProcessor)customProcessor;
        }

        var processors = _serviceProvider.GetServices<IEnrichmentProcessor>();

        foreach (var processor in processors)
        {
            if (processor.SupportsType(feedType))
            {
                _logger.LogDebug("Using {ProcessorType} for feed type {FeedType}",
                    processor.GetType().Name, feedType);
                return processor;
            }
        }

        throw new NotSupportedException($"No enrichment processor found for feed type {feedType}");
    }

    public IMappingProcessor GetMappingProcessor(FeedType feedType)
    {
        if (_customProcessors.TryGetValue((typeof(IMappingProcessor), feedType), out var customProcessor))
        {
            return (IMappingProcessor)customProcessor;
        }

        var processors = _serviceProvider.GetServices<IMappingProcessor>();

        foreach (var processor in processors)
        {
            if (processor.SupportsType(feedType))
            {
                _logger.LogDebug("Using {ProcessorType} for feed type {FeedType}",
                    processor.GetType().Name, feedType);
                return processor;
            }
        }

        throw new NotSupportedException($"No mapping processor found for feed type {feedType}");
    }

    public IExecutionProcessor GetExecutionProcessor(FeedType feedType)
    {
        if (_customProcessors.TryGetValue((typeof(IExecutionProcessor), feedType), out var customProcessor))
        {
            return (IExecutionProcessor)customProcessor;
        }

        var processors = _serviceProvider.GetServices<IExecutionProcessor>();

        foreach (var processor in processors)
        {
            if (processor.SupportsType(feedType))
            {
                _logger.LogDebug("Using {ProcessorType} for feed type {FeedType}",
                    processor.GetType().Name, feedType);
                return processor;
            }
        }

        throw new NotSupportedException($"No execution processor found for feed type {feedType}");
    }

    public void Register<TProcessor>(FeedType feedType, TProcessor processor) where TProcessor : class
    {
        var processorType = typeof(TProcessor);
        _customProcessors[(processorType, feedType)] = processor;
        _logger.LogInformation("Registered custom processor {ProcessorType} for feed type {FeedType}",
            processorType.Name, feedType);
    }
}
