using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models;

namespace InsuranceEIS.Application.Interfaces;

public interface IMappingService
{
    Task<object> MapToEISFormatAsync(
        EnrichedFeedData enrichedData,
        FeedType feedType,
        CancellationToken cancellationToken = default);

    Task LoadMappingConfigurationsAsync(FeedType feedType, CancellationToken cancellationToken = default);
}
