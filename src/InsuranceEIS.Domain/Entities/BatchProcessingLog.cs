// =============================================================================
// BatchProcessingLog - Database Entity for Batch Processing Tracking
// =============================================================================
// Tracks the processing status and results of BillableFeed batches.
// Each batch may contain multiple BillingDetailType items that are tracked
// individually in related entities.
// =============================================================================

using InsuranceEIS.Domain.Common;

namespace InsuranceEIS.Domain.Entities;

/// <summary>
/// Database entity for tracking batch processing
/// </summary>
public class BatchProcessingLog : BaseEntity
{
    /// <summary>
    /// Unique batch identifier
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Correlation ID from the source system
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Source file URL (Azure Data Lake blob URL)
    /// </summary>
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>
    /// Container name in Azure Data Lake
    /// </summary>
    public string ContainerName { get; set; } = string.Empty;

    /// <summary>
    /// Blob path within the container
    /// </summary>
    public string BlobPath { get; set; } = string.Empty;

    /// <summary>
    /// Current processing status
    /// </summary>
    public BatchProcessingStatus Status { get; set; } = BatchProcessingStatus.Received;

    /// <summary>
    /// Total number of items in the batch
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// Number of successfully processed items
    /// </summary>
    public int SuccessfulItems { get; set; }

    /// <summary>
    /// Number of items that failed validation
    /// </summary>
    public int FailedValidationItems { get; set; }

    /// <summary>
    /// Number of items that failed processing
    /// </summary>
    public int FailedProcessingItems { get; set; }

    /// <summary>
    /// When the batch was received
    /// </summary>
    public DateTime ReceivedAt { get; set; }

    /// <summary>
    /// When processing started
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// When processing completed
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Error message if batch failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// JSON array of warnings
    /// </summary>
    public string? WarningsJson { get; set; }

    /// <summary>
    /// Archive location after processing
    /// </summary>
    public string? ArchiveUrl { get; set; }

    /// <summary>
    /// Source system identifier
    /// </summary>
    public string? SourceSystem { get; set; }

    /// <summary>
    /// Event Grid event ID that triggered this batch
    /// </summary>
    public string? EventGridEventId { get; set; }

    /// <summary>
    /// Related item processing logs
    /// </summary>
    public ICollection<BillingItemProcessingLog> ItemLogs { get; set; } = new List<BillingItemProcessingLog>();

    /// <summary>
    /// Related rejection records
    /// </summary>
    public ICollection<BillingItemRejection> Rejections { get; set; } = new List<BillingItemRejection>();
}

/// <summary>
/// Batch processing status enumeration
/// </summary>
public enum BatchProcessingStatus
{
    /// <summary>
    /// Batch has been received but not yet started
    /// </summary>
    Received = 0,

    /// <summary>
    /// Downloading file from Data Lake
    /// </summary>
    Downloading = 1,

    /// <summary>
    /// Processing items
    /// </summary>
    Processing = 2,

    /// <summary>
    /// Batch completed successfully
    /// </summary>
    Completed = 3,

    /// <summary>
    /// Batch completed with some failures
    /// </summary>
    CompletedWithFailures = 4,

    /// <summary>
    /// Batch failed
    /// </summary>
    Failed = 5,

    /// <summary>
    /// Batch processing timed out
    /// </summary>
    TimedOut = 6
}
