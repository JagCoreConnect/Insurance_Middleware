using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Interfaces;

public interface IFeedProcessingLogRepository : IRepository<FeedProcessingLog>
{
    Task<FeedProcessingLog?> GetByFeedIdentifierAsync(string feedIdentifier, CancellationToken cancellationToken = default);
    Task<IEnumerable<FeedProcessingLog>> GetByStatusAsync(ProcessingStatus status, CancellationToken cancellationToken = default);
    Task<IEnumerable<FeedProcessingLog>> GetFailedFeedsAsync(int maxRetries, CancellationToken cancellationToken = default);
}
