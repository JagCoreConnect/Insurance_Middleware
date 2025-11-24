// =============================================================================
// ProcessBillingItemCommand - Command to process a single BillingDetailType item
// =============================================================================
// This command is sent by the BatchCoordinatorSaga to process individual
// BillingDetailType items. Each item is processed by a BillingItemSaga instance.
// =============================================================================

using NServiceBus;

namespace InsuranceEIS.Messages.Commands;

/// <summary>
/// Command to process a single BillingDetailType item from a batch
/// </summary>
public class ProcessBillingItemCommand : ICommand
{
    /// <summary>
    /// Parent batch ID
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Unique identifier for this billing item processing job
    /// </summary>
    public Guid ItemId { get; set; }

    /// <summary>
    /// Correlation ID from the parent batch
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Index of this item in the batch (0-based)
    /// </summary>
    public int ItemIndex { get; set; }

    /// <summary>
    /// The serialized BillingDetailType item as JSON
    /// </summary>
    public string ItemDataJson { get; set; } = string.Empty;

    /// <summary>
    /// When the command was created
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Command to validate a billing item
/// </summary>
public class ValidateBillingItemCommand : ICommand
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
    /// Correlation ID
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// The serialized BillingDetailType item as JSON
    /// </summary>
    public string ItemDataJson { get; set; } = string.Empty;
}

/// <summary>
/// Command to finalize batch processing
/// </summary>
public class FinalizeBatchCommand : ICommand
{
    /// <summary>
    /// Batch ID to finalize
    /// </summary>
    public Guid BatchId { get; set; }

    /// <summary>
    /// Correlation ID
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;
}
