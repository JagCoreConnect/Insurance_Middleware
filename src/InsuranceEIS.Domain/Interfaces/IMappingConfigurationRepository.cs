using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Interfaces;

public interface IMappingConfigurationRepository : IRepository<MappingConfiguration>
{
    Task<IEnumerable<MappingConfiguration>> GetByFeedTypeAsync(FeedType feedType, CancellationToken cancellationToken = default);
    Task<IEnumerable<MappingConfiguration>> GetActiveMappingsAsync(FeedType feedType, CancellationToken cancellationToken = default);
}
