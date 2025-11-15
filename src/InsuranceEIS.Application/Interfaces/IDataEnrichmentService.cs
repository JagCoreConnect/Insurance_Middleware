using InsuranceEIS.Domain.Models;

namespace InsuranceEIS.Application.Interfaces;

public interface IDataEnrichmentService
{
    Task<EnrichedFeedData> EnrichAsync(
        string feedIdentifier,
        Dictionary<string, object> parsedData,
        CancellationToken cancellationToken = default);

    Task<bool> ValidateEnrichedDataAsync(
        EnrichedFeedData enrichedData,
        CancellationToken cancellationToken = default);
}
