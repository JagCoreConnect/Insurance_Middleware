using InsuranceEIS.Domain.Entities;

namespace InsuranceEIS.Domain.Interfaces;

public interface IEnrichmentCacheRepository : IRepository<EnrichmentCache>
{
    Task<EnrichmentCache?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task<IEnumerable<EnrichmentCache>> GetExpiredEntriesAsync(CancellationToken cancellationToken = default);
    Task DeleteExpiredEntriesAsync(CancellationToken cancellationToken = default);
}
