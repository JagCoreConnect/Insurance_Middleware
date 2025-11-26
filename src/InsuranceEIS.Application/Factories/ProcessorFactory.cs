// =============================================================================
// ProcessorFactory - Factory Pattern + Strategy Pattern Implementation
// =============================================================================
// This factory is the KEY to the system's extensibility and allows adding new
// feed types without modifying the saga or handlers.
//
// DESIGN PATTERNS USED:
//
// 1. FACTORY PATTERN
//    - Centralizes processor creation logic
//    - Abstracts processor selection from consumers
//    - Returns appropriate processor based on feed type
//
// 2. STRATEGY PATTERN
//    - Each processor implements SupportsType(FeedType) method
//    - Factory iterates through registered processors
//    - Selects first processor that supports the feed type
//    - Enables runtime processor selection without if/else chains
//
// 3. DEPENDENCY INJECTION
//    - Uses IServiceProvider to discover registered processors
//    - All processors are registered in DI container (Program.cs)
//    - Factory resolves processors at runtime
//
// HOW TO ADD A NEW FEED TYPE:
// 1. Create new processor class implementing IValidationProcessor (or other interface)
// 2. Implement SupportsType() to return true for your feed type
// 3. Register processor in Program.cs DI container
// 4. Done! Factory automatically discovers and uses it
//
// NO SAGA CHANGES REQUIRED!
// =============================================================================

using System.Collections.Concurrent;
using InsuranceEIS.Application.Interfaces.Factories;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Factories;

/// <summary>
/// Factory for creating feed-specific processors using strategy pattern
/// Thread-safe and registered as Singleton in DI container
/// </summary>
public class ProcessorFactory : IProcessorFactory
{
    private readonly IServiceProvider _serviceProvider;  // Used to resolve processors from DI
    private readonly ILogger<ProcessorFactory> _logger;

    // Optional: Support for runtime processor registration
    // This allows dynamic processor registration without restarting the application
    // Using ConcurrentDictionary for thread-safe concurrent reads/writes
    private readonly ConcurrentDictionary<(Type ProcessorType, FeedType FeedType), object> _customProcessors = new();

    /// <summary>
    /// Constructor with dependency injection
    /// </summary>
    /// <param name="serviceProvider">DI container for resolving registered processors</param>
    /// <param name="logger">Logger for diagnostic information</param>
    public ProcessorFactory(IServiceProvider serviceProvider, ILogger<ProcessorFactory> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Get the appropriate validation processor for a given feed type
    /// </summary>
    /// <param name="feedType">The type of feed to process (Policy, Billing, Claims, etc.)</param>
    /// <returns>A validation processor that supports the specified feed type</returns>
    /// <exception cref="NotSupportedException">Thrown if no processor supports the feed type</exception>
    /// <remarks>
    /// STRATEGY PATTERN IN ACTION:
    /// 1. Checks custom registered processors first (runtime registration)
    /// 2. Resolves all IValidationProcessor implementations from DI
    /// 3. Iterates through processors calling SupportsType(feedType)
    /// 4. Returns the first processor that returns true
    /// 5. Throws exception if no processor found
    ///
    /// Example processors:
    /// - PolicyValidationProcessor.SupportsType(FeedType.Policy) => true
    /// - BillingValidationProcessor.SupportsType(FeedType.Billing) => true
    /// - ClaimsValidationProcessor.SupportsType(FeedType.Claims) => true
    /// </remarks>
    public IValidationProcessor GetValidationProcessor(FeedType feedType)
    {
        // -------------------------------------------------------------------------
        // STEP 1: Check for Custom Registered Processor
        // -------------------------------------------------------------------------
        // Allow runtime processor registration for testing or dynamic scenarios
        if (_customProcessors.TryGetValue((typeof(IValidationProcessor), feedType), out var customProcessor))
        {
            return (IValidationProcessor)customProcessor;
        }

        // -------------------------------------------------------------------------
        // STEP 2: Resolve All Registered Processors from DI
        // -------------------------------------------------------------------------
        // GetServices<T> returns all registered implementations of IValidationProcessor
        // These were registered in Program.cs like:
        //   builder.Services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();
        //   builder.Services.AddScoped<IValidationProcessor, BillingValidationProcessor>();
        var processors = _serviceProvider.GetServices<IValidationProcessor>();

        // -------------------------------------------------------------------------
        // STEP 3: Apply Strategy Pattern - Find Supporting Processor
        // -------------------------------------------------------------------------
        // Iterate through processors and call SupportsType() on each
        // Return the first one that supports this feed type
        foreach (var processor in processors)
        {
            if (processor.SupportsType(feedType))
            {
                _logger.LogDebug("Using {ProcessorType} for feed type {FeedType}",
                    processor.GetType().Name, feedType);
                return processor;
            }
        }

        // -------------------------------------------------------------------------
        // STEP 4: No Processor Found - Throw Exception
        // -------------------------------------------------------------------------
        // This indicates a configuration error - a feed type is being processed
        // but no processor was registered to handle it
        throw new NotSupportedException($"No validation processor found for feed type {feedType}");
    }

    /// <summary>
    /// Get the appropriate enrichment processor for a given feed type
    /// </summary>
    /// <param name="feedType">The type of feed to enrich</param>
    /// <returns>An enrichment processor that supports the specified feed type</returns>
    /// <remarks>
    /// Enrichment processors call the parent company SDK to get additional data:
    /// - Policy details (coverage, limits, deductibles)
    /// - Customer information (name, address, contact)
    /// - Billing account details
    ///
    /// GenericEnrichmentProcessor supports all feed types by default.
    /// Custom feed-specific processors can be added for special enrichment logic.
    /// </remarks>
    public IEnrichmentProcessor GetEnrichmentProcessor(FeedType feedType)
    {
        // Check custom registered processors
        if (_customProcessors.TryGetValue((typeof(IEnrichmentProcessor), feedType), out var customProcessor))
        {
            return (IEnrichmentProcessor)customProcessor;
        }

        // Get all enrichment processors from DI
        var processors = _serviceProvider.GetServices<IEnrichmentProcessor>();

        // Apply strategy pattern - find processor that supports this feed type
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

    /// <summary>
    /// Get the appropriate mapping processor for a given feed type
    /// </summary>
    /// <param name="feedType">The type of feed to map</param>
    /// <returns>A mapping processor that supports the specified feed type</returns>
    /// <remarks>
    /// Mapping processors transform source data to EIS target format:
    /// - Apply database-driven field mappings (from MappingConfigurations table)
    /// - Apply transformation rules (uppercase, lowercase, date formatting, etc.)
    /// - Handle conditional mappings based on business rules
    ///
    /// GenericMappingProcessor supports all feed types using database configuration.
    /// Custom processors can override for complex mapping logic.
    /// </remarks>
    public IMappingProcessor GetMappingProcessor(FeedType feedType)
    {
        // Check custom registered processors
        if (_customProcessors.TryGetValue((typeof(IMappingProcessor), feedType), out var customProcessor))
        {
            return (IMappingProcessor)customProcessor;
        }

        // Get all mapping processors from DI
        var processors = _serviceProvider.GetServices<IMappingProcessor>();

        // Apply strategy pattern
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

    /// <summary>
    /// Get the appropriate execution processor for a given feed type
    /// </summary>
    /// <param name="feedType">The type of feed to execute</param>
    /// <returns>An execution processor that supports the specified feed type</returns>
    /// <remarks>
    /// Execution processors send data to the EIS API:
    /// - Determine correct EIS endpoint based on feed type
    /// - Build HTTP request with proper headers and authentication
    /// - POST JSON payload to EIS
    /// - Handle EIS response and errors
    ///
    /// GenericExecutionProcessor supports all feed types.
    /// It uses EISIntegrationService which has Polly resilience policies:
    /// - Circuit Breaker: Opens after 5 failures, stays open 30 seconds
    /// - Retry with Jitter: 3 retries with exponential backoff
    /// </remarks>
    public IExecutionProcessor GetExecutionProcessor(FeedType feedType)
    {
        // Check custom registered processors
        if (_customProcessors.TryGetValue((typeof(IExecutionProcessor), feedType), out var customProcessor))
        {
            return (IExecutionProcessor)customProcessor;
        }

        // Get all execution processors from DI
        var processors = _serviceProvider.GetServices<IExecutionProcessor>();

        // Apply strategy pattern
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

    /// <summary>
    /// Register a custom processor at runtime (optional feature)
    /// </summary>
    /// <typeparam name="TProcessor">The processor interface type</typeparam>
    /// <param name="feedType">The feed type this processor handles</param>
    /// <param name="processor">The processor instance</param>
    /// <remarks>
    /// This allows runtime processor registration for scenarios like:
    /// - Testing with mock processors
    /// - Dynamic processor loading from plugins
    /// - A/B testing different processors
    /// - Feature flags to enable/disable processors
    ///
    /// Custom processors take precedence over DI-registered processors.
    /// </remarks>
    public void Register<TProcessor>(FeedType feedType, TProcessor processor) where TProcessor : class
    {
        var processorType = typeof(TProcessor);

        // Store processor in dictionary keyed by (ProcessorType, FeedType)
        _customProcessors[(processorType, feedType)] = processor;

        _logger.LogInformation("Registered custom processor {ProcessorType} for feed type {FeedType}",
            processorType.Name, feedType);
    }
}
