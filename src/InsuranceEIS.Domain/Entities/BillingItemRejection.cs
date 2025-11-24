// =============================================================================
// BillingItemRejection - Database Entity for Validation Rejections
// =============================================================================
// Stores items that failed business validation rules. This is NOT a DLQ!
// DLQ is for technical failures (network, timeout, etc.). This table stores
// items that were explicitly rejected due to business rule violations.
//
// WHY NOT DLQ?
// - DLQ implies automatic retry possibility
// - Business rejections require human review and data correction
// - Rejection records need full context for analysis and reporting
// - Allows for resubmission after data correction at source
// =============================================================================

using InsuranceEIS.Domain.Common;

namespace InsuranceEIS.Domain.Entities;

/// <summary>
/// Database entity for storing items that failed business validation
/// </summary>
public class BillingItemRejection : BaseEntity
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
    /// Original item data as JSON (full data for analysis/resubmission)
    /// </summary>
    public string ItemDataJson { get; set; } = string.Empty;

    /// <summary>
    /// Validation errors as JSON array
    /// </summary>
    public string ValidationErrorsJson { get; set; } = string.Empty;

    /// <summary>
    /// When the rejection was recorded
    /// </summary>
    public DateTime RejectedAt { get; set; }

    /// <summary>
    /// Whether this rejection has been reviewed
    /// </summary>
    public bool IsReviewed { get; set; }

    /// <summary>
    /// When the rejection was reviewed
    /// </summary>
    public DateTime? ReviewedAt { get; set; }

    /// <summary>
    /// Who reviewed the rejection
    /// </summary>
    public string? ReviewedBy { get; set; }

    /// <summary>
    /// Review notes/comments
    /// </summary>
    public string? ReviewNotes { get; set; }

    /// <summary>
    /// Resolution status
    /// </summary>
    public RejectionResolutionStatus ResolutionStatus { get; set; } = RejectionResolutionStatus.Pending;

    /// <summary>
    /// Resolution notes
    /// </summary>
    public string? ResolutionNotes { get; set; }

    /// <summary>
    /// Navigation property to parent batch
    /// </summary>
    public BatchProcessingLog? BatchLog { get; set; }
}

/// <summary>
/// Resolution status for rejected items
/// </summary>
public enum RejectionResolutionStatus
{
    /// <summary>
    /// Pending review
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Under review
    /// </summary>
    UnderReview = 1,

    /// <summary>
    /// Data corrected at source, awaiting resubmission
    /// </summary>
    CorrectedAtSource = 2,

    /// <summary>
    /// Manually resolved/processed
    /// </summary>
    ManuallyResolved = 3,

    /// <summary>
    /// Marked as acceptable/expected rejection
    /// </summary>
    AcceptableRejection = 4,

    /// <summary>
    /// Rejected - no action needed
    /// </summary>
    NoActionNeeded = 5,

    /// <summary>
    /// Escalated for further investigation
    /// </summary>
    Escalated = 6
}
