// =============================================================================
// IBillingItemRejectionRepository - Repository Interface for Rejections
// =============================================================================

using InsuranceEIS.Domain.Entities;

namespace InsuranceEIS.Domain.Interfaces;

/// <summary>
/// Repository interface for billing item rejection operations
/// </summary>
public interface IBillingItemRejectionRepository : IRepository<BillingItemRejection>
{
    /// <summary>
    /// Add a new rejection record
    /// </summary>
    Task AddRejectionAsync(
        Guid batchId,
        Guid itemId,
        string correlationId,
        string itemIdentifier,
        string organization,
        string productLine,
        string transactionType,
        string itemDataJson,
        object validationErrors,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get rejections by batch ID
    /// </summary>
    Task<IEnumerable<BillingItemRejection>> GetByBatchIdAsync(
        Guid batchId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get rejections by correlation ID
    /// </summary>
    Task<IEnumerable<BillingItemRejection>> GetByCorrelationIdAsync(
        string correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get unreviewed rejections
    /// </summary>
    Task<IEnumerable<BillingItemRejection>> GetUnreviewedAsync(
        int? limit = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get rejections by resolution status
    /// </summary>
    Task<IEnumerable<BillingItemRejection>> GetByResolutionStatusAsync(
        RejectionResolutionStatus status,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get rejections by organization
    /// </summary>
    Task<IEnumerable<BillingItemRejection>> GetByOrganizationAsync(
        string organization,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get rejection count by organization
    /// </summary>
    Task<Dictionary<string, int>> GetRejectionCountsByOrganizationAsync(
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Mark rejection as reviewed
    /// </summary>
    Task MarkAsReviewedAsync(
        Guid rejectionId,
        string reviewedBy,
        string? reviewNotes = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update resolution status
    /// </summary>
    Task UpdateResolutionStatusAsync(
        Guid rejectionId,
        RejectionResolutionStatus status,
        string? resolutionNotes = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get rejection statistics
    /// </summary>
    Task<RejectionStatistics> GetStatisticsAsync(
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Statistics summary for rejections
/// </summary>
public class RejectionStatistics
{
    public int TotalRejections { get; set; }
    public int PendingReview { get; set; }
    public int Reviewed { get; set; }
    public Dictionary<string, int> ByOrganization { get; set; } = new();
    public Dictionary<string, int> ByProductLine { get; set; } = new();
    public Dictionary<string, int> ByValidationRule { get; set; } = new();
    public Dictionary<RejectionResolutionStatus, int> ByResolutionStatus { get; set; } = new();
}
