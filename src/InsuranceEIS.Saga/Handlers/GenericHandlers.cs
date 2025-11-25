using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Application.Interfaces.Factories;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga.Handlers;

/// <summary>
/// Generic validation handler using processor factory
/// </summary>
public class GenericValidateFeedHandler : IHandleMessages<ValidateFeedCommand>
{
    private readonly IProcessorFactory _processorFactory;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<GenericValidateFeedHandler> _logger;

    public GenericValidateFeedHandler(
        IProcessorFactory processorFactory,
        IFeedProcessingLogRepository feedRepository,
        ILogger<GenericValidateFeedHandler> logger)
    {
        _processorFactory = processorFactory;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(ValidateFeedCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Processing validation for feed {FeedIdentifier}", message.FeedIdentifier);

        var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
        if (feed == null)
        {
            _logger.LogError("Feed not found: {FeedId}", message.FeedProcessingLogId);
            return;
        }

        try
        {
            // Get the appropriate processor for this feed type
            var processor = _processorFactory.GetValidationProcessor(feed.FeedType);

            // Execute validation using the processor
            var result = await processor.ProcessAsync(message.RawXmlContent, feed.FeedType, context.CancellationToken);

            feed.Status = result.IsSuccess ? ProcessingStatus.Validated : ProcessingStatus.Failed;
            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            // Publish event
            var validationEvent = new ValidationCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsValid = result.IsSuccess,
                ValidationErrors = result.Errors,
                ParsedData = result.Data ?? new Dictionary<string, object>(),
                CorrelationId = message.CorrelationId
            };

            await context.Publish(validationEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception during validation for feed {FeedIdentifier}", message.FeedIdentifier);

            feed.Status = ProcessingStatus.Failed;
            feed.ErrorDetails = $"Validation processor error: {ex.Message}";
            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            // Publish failure event to keep saga in control
            var failedEvent = new ProcessingFailedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                FailureReason = $"Validation processor exception: {ex.Message}",
                FailedStep = "Validation",
                IsTransientError = false, // Processor exceptions are usually configuration errors
                RetryCount = 0,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(failedEvent);
        }
    }
}

/// <summary>
/// Generic enrichment handler using processor factory
/// </summary>
public class GenericEnrichFeedHandler : IHandleMessages<EnrichFeedCommand>
{
    private readonly IProcessorFactory _processorFactory;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<GenericEnrichFeedHandler> _logger;

    public GenericEnrichFeedHandler(
        IProcessorFactory processorFactory,
        IFeedProcessingLogRepository feedRepository,
        ILogger<GenericEnrichFeedHandler> logger)
    {
        _processorFactory = processorFactory;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(EnrichFeedCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Processing enrichment for feed {FeedIdentifier}", message.FeedIdentifier);

        var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
        if (feed == null)
        {
            _logger.LogError("Feed not found: {FeedId}", message.FeedProcessingLogId);
            return;
        }

        try
        {
            var processor = _processorFactory.GetEnrichmentProcessor(feed.FeedType);
            var result = await processor.ProcessAsync(message.ParsedData, feed.FeedType, context.CancellationToken);

            if (result.IsSuccess && result.Data != null)
            {
                feed.Status = ProcessingStatus.Enriched;
                feed.EnrichedData = JsonSerializer.Serialize(result.Data, JsonSerializationOptions.Default);
            }
            else
            {
                feed.Status = ProcessingStatus.Failed;
                feed.ErrorDetails = string.Join("; ", result.Errors);
            }

            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            var enrichmentEvent = new EnrichmentCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = result.IsSuccess,
                EnrichedDataJson = result.Data != null ? JsonSerializer.Serialize(result.Data, JsonSerializationOptions.Default) : string.Empty,
                Warnings = result.Warnings,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(enrichmentEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception during enrichment for feed {FeedIdentifier}", message.FeedIdentifier);

            feed.Status = ProcessingStatus.Failed;
            feed.ErrorDetails = $"Enrichment processor error: {ex.Message}";
            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            // Publish failure event to keep saga in control
            var failedEvent = new ProcessingFailedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                FailureReason = $"Enrichment processor exception: {ex.Message}",
                FailedStep = "Enrichment",
                IsTransientError = true, // Network/SDK errors are usually transient
                RetryCount = 0,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(failedEvent);
        }
    }
}

/// <summary>
/// Generic mapping handler using processor factory
/// </summary>
public class GenericMapFeedHandler : IHandleMessages<MapFeedCommand>
{
    private readonly IProcessorFactory _processorFactory;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<GenericMapFeedHandler> _logger;

    public GenericMapFeedHandler(
        IProcessorFactory processorFactory,
        IFeedProcessingLogRepository feedRepository,
        ILogger<GenericMapFeedHandler> logger)
    {
        _processorFactory = processorFactory;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(MapFeedCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Processing mapping for feed {FeedIdentifier}", message.FeedIdentifier);

        var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
        if (feed == null)
        {
            _logger.LogError("Feed not found: {FeedId}", message.FeedProcessingLogId);
            return;
        }

        try
        {
            var enrichedData = JsonSerializer.Deserialize<Domain.Models.EnrichedFeedData>(message.EnrichedDataJson);
            if (enrichedData == null)
            {
                _logger.LogError("Failed to deserialize enriched data");
                return;
            }

            var processor = _processorFactory.GetMappingProcessor(feed.FeedType);
            var result = await processor.ProcessAsync(enrichedData, feed.FeedType, context.CancellationToken);

            if (result.IsSuccess && result.Data != null)
            {
                feed.Status = ProcessingStatus.Mapped;
                feed.MappedData = JsonSerializer.Serialize(result.Data, JsonSerializationOptions.Default);
            }
            else
            {
                feed.Status = ProcessingStatus.Failed;
                feed.ErrorDetails = string.Join("; ", result.Errors);
            }

            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            var mappingEvent = new MappingCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = result.IsSuccess,
                MappedDataJson = result.Data != null ? JsonSerializer.Serialize(result.Data, JsonSerializationOptions.Default) : string.Empty,
                FeedType = message.FeedType,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(mappingEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception during mapping for feed {FeedIdentifier}", message.FeedIdentifier);

            feed.Status = ProcessingStatus.Failed;
            feed.ErrorDetails = $"Mapping processor error: {ex.Message}";
            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            // Publish failure event to keep saga in control
            var failedEvent = new ProcessingFailedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                FailureReason = $"Mapping processor exception: {ex.Message}",
                FailedStep = "Mapping",
                IsTransientError = false, // Mapping errors are usually configuration issues
                RetryCount = 0,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(failedEvent);
        }
    }
}

/// <summary>
/// Generic execution handler using processor factory
/// </summary>
public class GenericExecuteEISIntegrationHandler : IHandleMessages<ExecuteEISIntegrationCommand>
{
    private readonly IProcessorFactory _processorFactory;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<GenericExecuteEISIntegrationHandler> _logger;

    public GenericExecuteEISIntegrationHandler(
        IProcessorFactory processorFactory,
        IFeedProcessingLogRepository feedRepository,
        ILogger<GenericExecuteEISIntegrationHandler> logger)
    {
        _processorFactory = processorFactory;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(ExecuteEISIntegrationCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Processing EIS execution for feed {FeedIdentifier}", message.FeedIdentifier);

        var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
        if (feed == null)
        {
            _logger.LogError("Feed not found: {FeedId}", message.FeedProcessingLogId);
            return;
        }

        try
        {
            var mappedData = JsonSerializer.Deserialize<object>(message.MappedDataJson);
            if (mappedData == null)
            {
                _logger.LogError("Failed to deserialize mapped data");
                return;
            }

            var processor = _processorFactory.GetExecutionProcessor(feed.FeedType);
            var result = await processor.ProcessAsync(mappedData, feed.FeedType, context.CancellationToken);

            if (result.IsSuccess)
            {
                feed.Status = ProcessingStatus.Completed;
                feed.EISResponse = result.Data;
                feed.CompletedAt = DateTime.UtcNow;
            }
            else
            {
                feed.Status = ProcessingStatus.Failed;
                feed.ErrorDetails = string.Join("; ", result.Errors);
            }

            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            var executionEvent = new EISExecutionCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = result.IsSuccess,
                EISResponse = result.Data,
                ErrorMessage = result.Errors.FirstOrDefault(),
                CorrelationId = message.CorrelationId
            };

            await context.Publish(executionEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception during EIS execution for feed {FeedIdentifier}", message.FeedIdentifier);

            feed.Status = ProcessingStatus.Failed;
            feed.ErrorDetails = $"Execution processor error: {ex.Message}";
            await _feedRepository.UpdateAsync(feed);
            await _feedRepository.SaveChangesAsync();

            // Publish failure event to keep saga in control
            var failedEvent = new ProcessingFailedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                FailureReason = $"Execution processor exception: {ex.Message}",
                FailedStep = "Execution",
                IsTransientError = true, // Network/API errors are usually transient
                RetryCount = 0,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(failedEvent);
        }
    }
}
