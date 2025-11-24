// =============================================================================
// BillableFeedReceivedEvent - Event raised when a BillableFeed file is ready
// =============================================================================
// This event is published when Azure Event Grid notifies us that a new
// BillableFeed XML file has been uploaded to Azure Data Lake Storage Gen2.
// It triggers the BatchCoordinatorSaga to start batch processing.
// =============================================================================

using NServiceBus;

namespace InsuranceEIS.Messages.Events;

/// <summary>
/// Event published when a new BillableFeed file is ready for processing.
/// This event originates from Azure Event Grid blob created notifications.
/// </summary>
public class BillableFeedReceivedEvent : IEvent
{
    /// <summary>
    /// Unique identifier for this batch processing job
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Correlation ID from the BillableFeed XML (for tracking across systems)
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// The Azure Blob Storage URL where the file is located
    /// </summary>
    public string BlobUrl { get; set; } = string.Empty;

    /// <summary>
    /// The container name in Azure Data Lake Storage Gen2
    /// </summary>
    public string ContainerName { get; set; } = string.Empty;

    /// <summary>
    /// The blob path within the container
    /// </summary>
    public string BlobPath { get; set; } = string.Empty;

    /// <summary>
    /// File size in bytes
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// Content type of the blob (expected: application/xml)
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Source system identifier (from Event Grid event data)
    /// </summary>
    public string? SourceSystem { get; set; }

    /// <summary>
    /// When the file was created/uploaded in Azure
    /// </summary>
    public DateTime FileCreatedAt { get; set; }

    /// <summary>
    /// When this event was received
    /// </summary>
    public DateTime ReceivedAt { get; set; }

    /// <summary>
    /// Event Grid event ID for traceability
    /// </summary>
    public string? EventGridEventId { get; set; }
}
