using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InsuranceEIS.Persistence.Repositories;

public class FeedProcessingLogRepository : Repository<FeedProcessingLog>, IFeedProcessingLogRepository
{
    public FeedProcessingLogRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<FeedProcessingLog?> GetByFeedIdentifierAsync(
        string feedIdentifier,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(f => f.ProcessingAudits)
            .FirstOrDefaultAsync(f => f.FeedIdentifier == feedIdentifier, cancellationToken);
    }

    public async Task<IEnumerable<FeedProcessingLog>> GetByStatusAsync(
        ProcessingStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(f => f.Status == status)
            .OrderBy(f => f.ReceivedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<FeedProcessingLog>> GetFailedFeedsAsync(
        int maxRetries,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(f => f.Status == ProcessingStatus.Failed && f.RetryCount < maxRetries)
            .OrderBy(f => f.ReceivedAt)
            .ToListAsync(cancellationToken);
    }
}
