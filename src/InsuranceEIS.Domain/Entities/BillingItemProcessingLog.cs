// =============================================================================
// BillingItemProcessingLog - Database Entity for Individual Item Tracking
// =============================================================================
// Tracks the processing status and results of individual BillingDetailType
// items within a batch. Related to BatchProcessingLog via BatchId.
// =============================================================================

using InsuranceEIS.Domain.Common;

namespace InsuranceEIS.Domain.Entities;

/// <summary>
/// Database entity for tracking individual billing item processing
/// </summary>
public class BillingItemProcessingLog : BaseEntity
{
    /// <summary>
    /// Parent batch ID
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Unique item identifier
    /// </summary>
    public Guid ItemId { get; set; }

    /// <summary>
    /// Correlation ID from the source system
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Item identifier from the source data
    /// </summary>
    public string ItemIdentifier { get; set; } = string.Empty;

    /// <summary>
    /// Index of item within the batch
    /// </summary>
    public int ItemIndex { get; set; }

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
    /// Current processing status
    /// </summary>
    public ItemProcessingStatus Status { get; set; } = ItemProcessingStatus.Pending;

    /// <summary>
    /// When processing started
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// When processing completed
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Original item data as JSON
    /// </summary>
    public string? ItemDataJson { get; set; }

    /// <summary>
    /// Processing result data as JSON
    /// </summary>
    public string? ResultDataJson { get; set; }

    /// <summary>
    /// Error message if processing failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Retry count
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Navigation property to parent batch
    /// </summary>
    public BatchProcessingLog? BatchLog { get; set; }
}

/// <summary>
/// Item processing status enumeration
/// </summary>
public enum ItemProcessingStatus
{
    /// <summary>
    /// Item is pending processing
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Item is being validated
    /// </summary>
    Validating = 1,

    /// <summary>
    /// Item passed validation and is being processed
    /// </summary>
    Processing = 2,

    /// <summary>
    /// Item processed successfully
    /// </summary>
    Completed = 3,

    /// <summary>
    /// Item failed validation
    /// </summary>
    ValidationFailed = 4,

    /// <summary>
    /// Item failed processing
    /// </summary>
    ProcessingFailed = 5,

    /// <summary>
    /// Item was skipped
    /// </summary>
    Skipped = 6
}
