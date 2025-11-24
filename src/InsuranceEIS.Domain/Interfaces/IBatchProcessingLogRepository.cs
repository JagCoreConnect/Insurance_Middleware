// =============================================================================
// IBatchProcessingLogRepository - Repository Interface for Batch Processing
// =============================================================================

using InsuranceEIS.Domain.Entities;

namespace InsuranceEIS.Domain.Interfaces;

/// <summary>
/// Repository interface for batch processing log operations
/// </summary>
public interface IBatchProcessingLogRepository : IRepository<BatchProcessingLog>
{
    /// <summary>
    /// Get batch by batch ID
    /// </summary>
    Task<BatchProcessingLog?> GetByBatchIdAsync(
        Guid batchId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get batch by correlation ID
    /// </summary>
    Task<BatchProcessingLog?> GetByCorrelationIdAsync(
        string correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get batches by status
    /// </summary>
    Task<IEnumerable<BatchProcessingLog>> GetByStatusAsync(
        BatchProcessingStatus status,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get batches with failures that haven't been reviewed
    /// </summary>
    Task<IEnumerable<BatchProcessingLog>> GetUnreviewedFailedBatchesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get batches by date range
    /// </summary>
    Task<IEnumerable<BatchProcessingLog>> GetByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get batch with all related items
    /// </summary>
    Task<BatchProcessingLog?> GetWithItemsAsync(
        Guid batchId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get batch statistics for a date range
    /// </summary>
    Task<BatchStatistics> GetStatisticsAsync(
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Statistics summary for batch processing
/// </summary>
public class BatchStatistics
{
    public int TotalBatches { get; set; }
    public int TotalItems { get; set; }
    public int SuccessfulItems { get; set; }
    public int FailedItems { get; set; }
    public double AverageSuccessRate { get; set; }
    public TimeSpan AverageProcessingTime { get; set; }
    public Dictionary<BatchProcessingStatus, int> StatusBreakdown { get; set; } = new();
}
