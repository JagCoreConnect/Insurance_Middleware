// =============================================================================
// BatchCoordinatorSagaData - Saga State for Batch Processing
// =============================================================================
// Holds the state for BatchCoordinatorSaga that orchestrates BillableFeed
// batch processing. Tracks overall progress, individual item statuses,
// and collects results from all child sagas.
// =============================================================================

using InsuranceEIS.Domain.Enums;
using NServiceBus;

namespace InsuranceEIS.Saga;

/// <summary>
/// Saga data for batch processing coordinator
/// </summary>
public class BatchCoordinatorSagaData : ContainSagaData
{
    /// <summary>
    /// Unique identifier for this batch processing job
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Correlation ID from the BillableFeed XML
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Current processing status
    /// </summary>
    public ProcessingStatus CurrentStatus { get; set; } = ProcessingStatus.Received;

    /// <summary>
    /// Azure Blob URL where the file is stored
    /// </summary>
    public string BlobUrl { get; set; } = string.Empty;

    /// <summary>
    /// Container name in Azure Data Lake
    /// </summary>
    public string ContainerName { get; set; } = string.Empty;

    /// <summary>
    /// Blob path within the container
    /// </summary>
    public string BlobPath { get; set; } = string.Empty;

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
    /// Total number of items in the batch
    /// </summary>
    public int TotalItems { get; set; }

    /// <summary>
    /// Number of items that have been processed (successfully or failed)
    /// </summary>
    public int ProcessedItemCount { get; set; }

    /// <summary>
    /// Number of items that passed validation and were processed successfully
    /// </summary>
    public int SuccessfulItemCount { get; set; }

    /// <summary>
    /// Number of items that failed validation
    /// </summary>
    public int FailedValidationCount { get; set; }

    /// <summary>
    /// Number of items that failed processing (after validation)
    /// </summary>
    public int FailedProcessingCount { get; set; }

    /// <summary>
    /// List of item IDs that were processed
    /// </summary>
    public List<Guid> ProcessedItemIds { get; set; } = new();

    /// <summary>
    /// List of item IDs that failed validation
    /// </summary>
    public List<Guid> FailedValidationItemIds { get; set; } = new();

    /// <summary>
    /// Retry count for transient failures
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Last retry timestamp
    /// </summary>
    public DateTime? LastRetryAt { get; set; }

    /// <summary>
    /// Database record ID for the batch log
    /// </summary>
    public Guid? BatchProcessingLogId { get; set; }

    /// <summary>
    /// Any warnings encountered during processing
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Check if all items have been processed
    /// </summary>
    public bool IsComplete
    {
        get => ProcessedItemCount >= TotalItems;
        // ReSharper disable once ValueParameterNotUsed - Required for NServiceBus saga serialization
        set { }
    }

    /// <summary>
    /// Calculate success rate
    /// </summary>
    public double SuccessRate
    {
        get => TotalItems > 0 ? (double)SuccessfulItemCount / TotalItems * 100 : 0;
        // ReSharper disable once ValueParameterNotUsed - Required for NServiceBus saga serialization
        set { }
    }
}
