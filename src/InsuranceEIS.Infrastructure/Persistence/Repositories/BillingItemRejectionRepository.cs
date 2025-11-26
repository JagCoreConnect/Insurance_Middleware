// =============================================================================
// BillingItemRejectionRepository - Repository for Rejection Records
// =============================================================================
// Implements IBillingItemRejectionRepository for storing and retrieving
// items that failed business validation. Uses Entity Framework Core.
// =============================================================================

using System.Linq.Expressions;
using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for billing item rejection operations
/// </summary>
public class BillingItemRejectionRepository : IBillingItemRejectionRepository
{
    private readonly InsuranceEISDbContext _context;
    private readonly ILogger<BillingItemRejectionRepository> _logger;

    public BillingItemRejectionRepository(
        InsuranceEISDbContext context,
        ILogger<BillingItemRejectionRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region IRepository<BillingItemRejection> Implementation

    public async Task<BillingItemRejection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<BillingItemRejection>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections.ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BillingItemRejection>> FindAsync(Expression<Func<BillingItemRejection, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections.Where(predicate).ToListAsync(cancellationToken);
    }

    public async Task<BillingItemRejection> AddAsync(BillingItemRejection entity, CancellationToken cancellationToken = default)
    {
        await _context.BillingItemRejections.AddAsync(entity, cancellationToken);
        return entity;
    }

    public Task UpdateAsync(BillingItemRejection entity, CancellationToken cancellationToken = default)
    {
        _context.BillingItemRejections.Update(entity);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(BillingItemRejection entity, CancellationToken cancellationToken = default)
    {
        _context.BillingItemRejections.Remove(entity);
        return Task.CompletedTask;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region IBillingItemRejectionRepository Implementation

    public async Task AddRejectionAsync(
        Guid batchId,
        Guid itemId,
        string correlationId,
        string itemIdentifier,
        string organization,
        string productLine,
        string transactionType,
        string itemDataJson,
        object validationErrors,
        CancellationToken cancellationToken = default)
    {
        var rejection = new BillingItemRejection
        {
            BatchId = batchId,
            ItemId = itemId,
            CorrelationId = correlationId,
            ItemIdentifier = itemIdentifier,
            Organization = organization,
            ProductLine = productLine,
            TransactionType = transactionType,
            ItemDataJson = itemDataJson,
            ValidationErrorsJson = JsonSerializer.Serialize(validationErrors, JsonSerializationOptions.Default),
            RejectedAt = DateTime.UtcNow,
            IsReviewed = false,
            ResolutionStatus = RejectionResolutionStatus.Pending
        };

        await _context.BillingItemRejections.AddAsync(rejection, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogDebug(
            "Added rejection: ItemId={ItemId}, BatchId={BatchId}",
            itemId, batchId);
    }

    public async Task<IEnumerable<BillingItemRejection>> GetByBatchIdAsync(
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections
            .Where(r => r.BatchId == batchId)
            .OrderBy(r => r.RejectedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BillingItemRejection>> GetByCorrelationIdAsync(
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections
            .Where(r => r.CorrelationId == correlationId)
            .OrderByDescending(r => r.RejectedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BillingItemRejection>> GetUnreviewedAsync(
        int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BillingItemRejections
            .Where(r => !r.IsReviewed)
            .OrderBy(r => r.RejectedAt);

        if (limit.HasValue)
        {
            return await query.Take(limit.Value).ToListAsync(cancellationToken);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BillingItemRejection>> GetByResolutionStatusAsync(
        RejectionResolutionStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections
            .Where(r => r.ResolutionStatus == status)
            .OrderByDescending(r => r.RejectedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BillingItemRejection>> GetByOrganizationAsync(
        string organization,
        CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections
            .Where(r => r.Organization == organization)
            .OrderByDescending(r => r.RejectedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<string, int>> GetRejectionCountsByOrganizationAsync(
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.BillingItemRejections
            .Where(r => r.RejectedAt >= fromDate && r.RejectedAt <= toDate)
            .GroupBy(r => r.Organization)
            .Select(g => new { Organization = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Organization, x => x.Count, cancellationToken);
    }

    public async Task MarkAsReviewedAsync(
        Guid rejectionId,
        string reviewedBy,
        string? reviewNotes = null,
        CancellationToken cancellationToken = default)
    {
        var rejection = await _context.BillingItemRejections
            .FirstOrDefaultAsync(r => r.Id == rejectionId, cancellationToken);

        if (rejection != null)
        {
            rejection.IsReviewed = true;
            rejection.ReviewedAt = DateTime.UtcNow;
            rejection.ReviewedBy = reviewedBy;
            rejection.ReviewNotes = reviewNotes;
            rejection.UpdatedAt = DateTime.UtcNow;
            rejection.UpdatedBy = reviewedBy;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Marked rejection as reviewed: Id={RejectionId}, ReviewedBy={ReviewedBy}",
                rejectionId, reviewedBy);
        }
    }

    public async Task UpdateResolutionStatusAsync(
        Guid rejectionId,
        RejectionResolutionStatus status,
        string? resolutionNotes = null,
        CancellationToken cancellationToken = default)
    {
        var rejection = await _context.BillingItemRejections
            .FirstOrDefaultAsync(r => r.Id == rejectionId, cancellationToken);

        if (rejection != null)
        {
            rejection.ResolutionStatus = status;
            rejection.ResolutionNotes = resolutionNotes;
            rejection.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Updated rejection resolution status: Id={RejectionId}, Status={Status}",
                rejectionId, status);
        }
    }

    public async Task<RejectionStatistics> GetStatisticsAsync(
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        var rejections = await _context.BillingItemRejections
            .Where(r => r.RejectedAt >= fromDate && r.RejectedAt <= toDate)
            .ToListAsync(cancellationToken);

        return new RejectionStatistics
        {
            TotalRejections = rejections.Count,
            PendingReview = rejections.Count(r => !r.IsReviewed),
            Reviewed = rejections.Count(r => r.IsReviewed),
            ByOrganization = rejections
                .GroupBy(r => r.Organization)
                .ToDictionary(g => g.Key, g => g.Count()),
            ByProductLine = rejections
                .GroupBy(r => r.ProductLine)
                .ToDictionary(g => g.Key, g => g.Count()),
            ByResolutionStatus = rejections
                .GroupBy(r => r.ResolutionStatus)
                .ToDictionary(g => g.Key, g => g.Count())
        };
    }

    #endregion
}
