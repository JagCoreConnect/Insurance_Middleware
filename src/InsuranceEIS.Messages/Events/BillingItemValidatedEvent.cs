// =============================================================================
// Billing Item Processing Events - Events for individual item processing
// =============================================================================
// These events are used in the BillingItemSaga to track the processing
// status of individual BillingDetailType items within a batch.
// =============================================================================

using NServiceBus;

namespace InsuranceEIS.Messages.Events;

/// <summary>
/// Event published when a BillingDetailType item passes validation
/// </summary>
public class BillingItemValidatedEvent : IEvent
{
    /// <summary>
    /// Parent batch ID
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Unique identifier for this billing item
    /// </summary>
    public Guid ItemId { get; set; }

    /// <summary>
    /// Correlation ID from the parent batch
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// The item's unique identifier from the XML
    /// </summary>
    public string ItemIdentifier { get; set; } = string.Empty;

    /// <summary>
    /// Organization code
    /// </summary>
    public string Organization { get; set; } = string.Empty;

    /// <summary>
    /// Product line
    /// </summary>
    public string ProductLine { get; set; } = string.Empty;

    /// <summary>
    /// Transaction type
    /// </summary>
    public string TransactionType { get; set; } = string.Empty;

    /// <summary>
    /// When validation completed
    /// </summary>
    public DateTime ValidatedAt { get; set; }
}

/// <summary>
/// Event published when a BillingDetailType item fails validation
/// </summary>
public class BillingItemValidationFailedEvent : IEvent
{
    /// <summary>
    /// Parent batch ID
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Unique identifier for this billing item
    /// </summary>
    public Guid ItemId { get; set; }

    /// <summary>
    /// Correlation ID from the parent batch
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// The item's unique identifier from the XML
    /// </summary>
    public string ItemIdentifier { get; set; } = string.Empty;

    /// <summary>
    /// Organization code
    /// </summary>
    public string Organization { get; set; } = string.Empty;

    /// <summary>
    /// Product line
    /// </summary>
    public string ProductLine { get; set; } = string.Empty;

    /// <summary>
    /// List of validation errors
    /// </summary>
    public List<ValidationErrorDetail> ValidationErrors { get; set; } = new();

    /// <summary>
    /// When validation failed
    /// </summary>
    public DateTime FailedAt { get; set; }
}

/// <summary>
/// Validation error detail for serialization
/// </summary>
public class ValidationErrorDetail
{
    /// <summary>
    /// Validation rule ID that failed
    /// </summary>
    public string RuleId { get; set; } = string.Empty;

    /// <summary>
    /// Field(s) that failed validation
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
/// Event published when a BillingDetailType item is successfully processed
/// </summary>
public class BillingItemProcessedEvent : IEvent
{
    /// <summary>
    /// Parent batch ID
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Unique identifier for this billing item
    /// </summary>
    public Guid ItemId { get; set; }

    /// <summary>
    /// Correlation ID from the parent batch
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// The item's unique identifier from the XML
    /// </summary>
    public string ItemIdentifier { get; set; } = string.Empty;

    /// <summary>
    /// When processing completed
    /// </summary>
    public DateTime ProcessedAt { get; set; }

    /// <summary>
    /// Any additional result data as JSON
    /// </summary>
    public string? ResultData { get; set; }
}

/// <summary>
/// Event published when batch processing is complete (all items processed)
/// </summary>
public class BatchProcessingCompletedEvent : IEvent
{
    /// <summary>
    /// Batch ID
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Correlation ID from the BillableFeed
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Total items in batch
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// Number of items successfully processed
    /// </summary>
    public int SuccessfulItems { get; set; }

    /// <summary>
    /// Number of items that failed validation
    /// </summary>
    public int FailedItems { get; set; }

    /// <summary>
    /// Number of items skipped
    /// </summary>
    public int SkippedItems { get; set; }

    /// <summary>
    /// When batch processing started
    /// </summary>
    public DateTime StartedAt { get; set; }

    /// <summary>
    /// When batch processing completed
    /// </summary>
    public DateTime CompletedAt { get; set; }

    /// <summary>
    /// Original blob URL
    /// </summary>
    public string BlobUrl { get; set; } = string.Empty;
}
