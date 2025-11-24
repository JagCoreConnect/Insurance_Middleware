// =============================================================================
// NotificationService - Dual Notification System Implementation
// =============================================================================
// This service publishes notifications via multiple channels:
// - NServiceBus: For internal event-driven processing
// - Azure Event Grid: For external subscribers
//
// Channel selection is configurable via appsettings.json, allowing:
// - NServiceBus only (default for local development)
// - Event Grid only
// - Both channels simultaneously (for production with external subscribers)
// =============================================================================

using System.Text.Json;
using Azure;
using Azure.Identity;
using Azure.Messaging.EventGrid;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NServiceBus;

namespace InsuranceEIS.Application.Services;

/// <summary>
/// Dual notification service implementation
/// </summary>
public class NotificationService : INotificationService
{
    private readonly IMessageSession? _messageSession;
    private readonly EventGridPublisherClient? _eventGridClient;
    private readonly NotificationOptions _options;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IOptions<NotificationOptions> options,
        ILogger<NotificationService> logger,
        IMessageSession? messageSession = null)
    {
        _options = options.Value;
        _logger = logger;
        _messageSession = messageSession;

        // Initialize Event Grid client if enabled
        if (_options.EnableEventGrid && !string.IsNullOrEmpty(_options.EventGridTopicEndpoint))
        {
            _eventGridClient = CreateEventGridClient();
        }
    }

    /// <summary>
    /// Create Event Grid publisher client based on configuration
    /// </summary>
    private EventGridPublisherClient CreateEventGridClient()
    {
        var endpoint = new Uri(_options.EventGridTopicEndpoint!);

        if (_options.EventGridUseManagedIdentity)
        {
            _logger.LogInformation("Using managed identity for Event Grid authentication");
            return new EventGridPublisherClient(endpoint, new DefaultAzureCredential());
        }

        if (!string.IsNullOrEmpty(_options.EventGridTopicKey))
        {
            _logger.LogInformation("Using key-based authentication for Event Grid");
            return new EventGridPublisherClient(endpoint, new AzureKeyCredential(_options.EventGridTopicKey));
        }

        throw new InvalidOperationException(
            "Event Grid is enabled but no authentication method is configured. " +
            "Set either EventGridUseManagedIdentity=true or provide EventGridTopicKey.");
    }

    /// <inheritdoc />
    public async Task NotifyBatchCompletedAsync(
        BatchCompletionNotification notification,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Sending batch completion notification: BatchId={BatchId}, Success={Success}, Total={Total}",
            notification.BatchId, notification.IsSuccess, notification.TotalItems);

        var tasks = new List<Task>();

        // Publish via NServiceBus if enabled
        if (_options.EnableNServiceBus && _messageSession != null)
        {
            tasks.Add(PublishNServiceBusBatchCompleted(notification));
        }

        // Publish via Event Grid if enabled
        if (_options.EnableEventGrid && _eventGridClient != null)
        {
            tasks.Add(PublishEventGridBatchCompleted(notification, cancellationToken));
        }

        if (!tasks.Any())
        {
            _logger.LogWarning("No notification channels are enabled");
            return;
        }

        await Task.WhenAll(tasks);

        _logger.LogDebug(
            "Batch completion notification sent via {ChannelCount} channel(s): BatchId={BatchId}",
            tasks.Count, notification.BatchId);
    }

    /// <inheritdoc />
    public async Task NotifyValidationFailuresAsync(
        ValidationFailureNotification notification,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Sending validation failure notification: BatchId={BatchId}, ItemId={ItemId}, Errors={ErrorCount}",
            notification.BatchId, notification.ItemId, notification.Errors.Count);

        var tasks = new List<Task>();

        // Publish via NServiceBus if enabled
        if (_options.EnableNServiceBus && _messageSession != null)
        {
            tasks.Add(PublishNServiceBusValidationFailure(notification));
        }

        // Publish via Event Grid if enabled
        if (_options.EnableEventGrid && _eventGridClient != null)
        {
            tasks.Add(PublishEventGridValidationFailure(notification, cancellationToken));
        }

        if (!tasks.Any())
        {
            _logger.LogWarning("No notification channels are enabled");
            return;
        }

        await Task.WhenAll(tasks);
    }

    /// <inheritdoc />
    public async Task SendCustomNotificationAsync(
        string eventType,
        string subject,
        object data,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Sending custom notification: EventType={EventType}, Subject={Subject}", eventType, subject);

        var tasks = new List<Task>();

        // Event Grid custom notification
        if (_options.EnableEventGrid && _eventGridClient != null)
        {
            var eventGridEvent = new EventGridEvent(
                subject,
                $"{_options.EventGridEventTypePrefix}.{eventType}",
                "1.0",
                BinaryData.FromObjectAsJson(data))
            {
                EventTime = DateTimeOffset.UtcNow
            };

            tasks.Add(_eventGridClient.SendEventAsync(eventGridEvent, cancellationToken));
        }

        if (tasks.Any())
        {
            await Task.WhenAll(tasks);
        }
    }

    #region NServiceBus Publishing

    private async Task PublishNServiceBusBatchCompleted(BatchCompletionNotification notification)
    {
        try
        {
            var nsbEvent = new BatchProcessingCompletedEvent
            {
                BatchId = notification.BatchId,
                CorrelationId = notification.CorrelationId,
                TotalItems = notification.TotalItems,
                SuccessfulItems = notification.SuccessfulItems,
                FailedItems = notification.FailedItems,
                SkippedItems = notification.TotalItems - notification.SuccessfulItems - notification.FailedItems,
                StartedAt = notification.StartedAt,
                CompletedAt = notification.CompletedAt,
                BlobUrl = notification.SourceUrl ?? string.Empty
            };

            await _messageSession!.Publish(nsbEvent);

            _logger.LogDebug(
                "Published batch completion via NServiceBus: BatchId={BatchId}",
                notification.BatchId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish batch completion via NServiceBus: BatchId={BatchId}",
                notification.BatchId);
            throw;
        }
    }

    private async Task PublishNServiceBusValidationFailure(ValidationFailureNotification notification)
    {
        try
        {
            var nsbEvent = new BillingItemValidationFailedEvent
            {
                BatchId = notification.BatchId,
                ItemId = notification.ItemId,
                CorrelationId = notification.CorrelationId,
                ItemIdentifier = notification.ItemIdentifier,
                Organization = notification.Organization,
                ProductLine = notification.ProductLine,
                ValidationErrors = notification.Errors.Select(e => new ValidationErrorDetail
                {
                    RuleId = e.RuleId,
                    Field = e.Field,
                    Message = e.Message,
                    Severity = e.Severity
                }).ToList(),
                FailedAt = notification.FailedAt
            };

            await _messageSession!.Publish(nsbEvent);

            _logger.LogDebug(
                "Published validation failure via NServiceBus: ItemId={ItemId}",
                notification.ItemId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish validation failure via NServiceBus: ItemId={ItemId}",
                notification.ItemId);
            throw;
        }
    }

    #endregion

    #region Event Grid Publishing

    private async Task PublishEventGridBatchCompleted(
        BatchCompletionNotification notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var eventData = new
            {
                batchId = notification.BatchId,
                correlationId = notification.CorrelationId,
                status = notification.IsSuccess ? "Completed" : "CompletedWithFailures",
                summary = new
                {
                    totalItems = notification.TotalItems,
                    successfulItems = notification.SuccessfulItems,
                    failedItems = notification.FailedItems,
                    successRate = notification.TotalItems > 0
                        ? (double)notification.SuccessfulItems / notification.TotalItems * 100
                        : 0
                },
                startedAt = notification.StartedAt,
                completedAt = notification.CompletedAt,
                durationMs = (notification.CompletedAt - notification.StartedAt).TotalMilliseconds,
                sourceUrl = notification.SourceUrl,
                warnings = notification.Warnings,
                message = notification.Summary
            };

            var eventGridEvent = new EventGridEvent(
                $"/batches/{notification.BatchId}",
                $"{_options.EventGridEventTypePrefix}.BatchCompleted",
                "1.0",
                BinaryData.FromObjectAsJson(eventData))
            {
                EventTime = DateTimeOffset.UtcNow
            };

            await _eventGridClient!.SendEventAsync(eventGridEvent, cancellationToken);

            _logger.LogDebug(
                "Published batch completion via Event Grid: BatchId={BatchId}",
                notification.BatchId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish batch completion via Event Grid: BatchId={BatchId}",
                notification.BatchId);
            throw;
        }
    }

    private async Task PublishEventGridValidationFailure(
        ValidationFailureNotification notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var eventData = new
            {
                batchId = notification.BatchId,
                itemId = notification.ItemId,
                correlationId = notification.CorrelationId,
                itemIdentifier = notification.ItemIdentifier,
                organization = notification.Organization,
                productLine = notification.ProductLine,
                errors = notification.Errors.Select(e => new
                {
                    ruleId = e.RuleId,
                    field = e.Field,
                    message = e.Message,
                    severity = e.Severity
                }).ToList(),
                failedAt = notification.FailedAt
            };

            var eventGridEvent = new EventGridEvent(
                $"/batches/{notification.BatchId}/items/{notification.ItemId}/validation-failed",
                $"{_options.EventGridEventTypePrefix}.ValidationFailed",
                "1.0",
                BinaryData.FromObjectAsJson(eventData))
            {
                EventTime = DateTimeOffset.UtcNow
            };

            await _eventGridClient!.SendEventAsync(eventGridEvent, cancellationToken);

            _logger.LogDebug(
                "Published validation failure via Event Grid: ItemId={ItemId}",
                notification.ItemId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish validation failure via Event Grid: ItemId={ItemId}",
                notification.ItemId);
            throw;
        }
    }

    #endregion
}
