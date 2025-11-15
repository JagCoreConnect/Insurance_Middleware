using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InsuranceEIS.Persistence.Repositories;

public class MappingConfigurationRepository : Repository<MappingConfiguration>, IMappingConfigurationRepository
{
    public MappingConfigurationRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<MappingConfiguration>> GetByFeedTypeAsync(
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(m => m.FeedType == feedType)
            .OrderBy(m => m.Order)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MappingConfiguration>> GetActiveMappingsAsync(
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(m => m.FeedType == feedType && m.IsActive)
            .OrderBy(m => m.Order)
            .ToListAsync(cancellationToken);
    }
}
