// =============================================================================
// INotificationService - Interface for Dual Notification System
// =============================================================================
// This interface defines operations for publishing notifications through
// multiple channels (NServiceBus and/or Azure Event Grid) based on configuration.
//
// FEATURES:
// - Publish to NServiceBus for internal event-driven processing
// - Publish to Azure Event Grid for external subscribers
// - Configurable channel selection via appsettings.json
// - Support for batch completion and validation failure notifications
// =============================================================================

namespace InsuranceEIS.Application.Interfaces;

/// <summary>
/// Service interface for publishing notifications via multiple channels
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Notify that batch processing has completed
    /// </summary>
    /// <param name="notification">Batch completion details</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task NotifyBatchCompletedAsync(
        BatchCompletionNotification notification,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Notify that items failed validation
    /// </summary>
    /// <param name="notification">Validation failure details</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task NotifyValidationFailuresAsync(
        ValidationFailureNotification notification,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Send a custom notification event
    /// </summary>
    /// <param name="eventType">Type of event</param>
    /// <param name="subject">Event subject</param>
    /// <param name="data">Event data payload</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task SendCustomNotificationAsync(
        string eventType,
        string subject,
        object data,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Notification for batch processing completion
/// </summary>
public class BatchCompletionNotification
{
    /// <summary>
    /// Batch identifier
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Correlation ID from the source system
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Whether batch completed successfully
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Total items in batch
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// Successfully processed items
    /// </summary>
    public int SuccessfulItems { get; set; }

    /// <summary>
    /// Failed items (validation or processing)
    /// </summary>
    public int FailedItems { get; set; }

    /// <summary>
    /// Processing start time
    /// </summary>
    public DateTime StartedAt { get; set; }

    /// <summary>
    /// Processing end time
    /// </summary>
    public DateTime CompletedAt { get; set; }

    /// <summary>
    /// Original source file URL
    /// </summary>
    public string? SourceUrl { get; set; }

    /// <summary>
    /// Any warnings generated during processing
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Summary message
    /// </summary>
    public string? Summary { get; set; }
}

/// <summary>
/// Notification for validation failures
/// </summary>
public class ValidationFailureNotification
{
    /// <summary>
    /// Batch identifier
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Correlation ID from the source system
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Failed item identifier
    /// </summary>
    public Guid ItemId { get; set; }

    /// <summary>
    /// Item identifier from the source data
    /// </summary>
    public string ItemIdentifier { get; set; } = string.Empty;

    /// <summary>
    /// Organization associated with the item
    /// </summary>
    public string Organization { get; set; } = string.Empty;

    /// <summary>
    /// Product line associated with the item
    /// </summary>
    public string ProductLine { get; set; } = string.Empty;

    /// <summary>
    /// List of validation errors
    /// </summary>
    public List<ValidationFailureDetail> Errors { get; set; } = new();

    /// <summary>
    /// When the failure was detected
    /// </summary>
    public DateTime FailedAt { get; set; }
}

/// <summary>
/// Detail of a validation failure
/// </summary>
public class ValidationFailureDetail
{
    /// <summary>
    /// Rule that failed
    /// </summary>
    public string RuleId { get; set; } = string.Empty;

    /// <summary>
    /// Field that failed validation
    /// </summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// Error message
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Severity level
    /// </summary>
    public string Severity { get; set; } = "Error";
}

/// <summary>
/// Configuration options for notification service
/// </summary>
public class NotificationOptions
{
    /// <summary>
    /// Configuration section name
    /// </summary>
    public const string SectionName = "Notifications";

    /// <summary>
    /// Enable NServiceBus notifications
    /// </summary>
    public bool EnableNServiceBus { get; set; } = true;

    /// <summary>
    /// Enable Azure Event Grid notifications
    /// </summary>
    public bool EnableEventGrid { get; set; } = false;

    /// <summary>
    /// Event Grid topic endpoint URL
    /// </summary>
    public string? EventGridTopicEndpoint { get; set; }

    /// <summary>
    /// Event Grid topic key (for key-based authentication)
    /// </summary>
    public string? EventGridTopicKey { get; set; }

    /// <summary>
    /// Use managed identity for Event Grid authentication
    /// </summary>
    public bool EventGridUseManagedIdentity { get; set; } = true;

    /// <summary>
    /// Event type prefix for Event Grid events
    /// </summary>
    public string EventGridEventTypePrefix { get; set; } = "InsuranceEIS.BillableFeed";

    /// <summary>
    /// Event source for Event Grid events
    /// </summary>
    public string EventGridEventSource { get; set; } = "/insuranceeis/billablefeed";
}
