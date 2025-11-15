using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InsuranceEIS.Persistence.Repositories;

public class EnrichmentCacheRepository : Repository<EnrichmentCache>, IEnrichmentCacheRepository
{
    public EnrichmentCacheRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<EnrichmentCache?> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(e => e.Key == key && e.ExpiresAt > DateTime.UtcNow, cancellationToken);
    }

    public async Task<IEnumerable<EnrichmentCache>> GetExpiredEntriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(e => e.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync(cancellationToken);
    }

    public async Task DeleteExpiredEntriesAsync(CancellationToken cancellationToken = default)
    {
        var expired = await GetExpiredEntriesAsync(cancellationToken);
        _dbSet.RemoveRange(expired);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
