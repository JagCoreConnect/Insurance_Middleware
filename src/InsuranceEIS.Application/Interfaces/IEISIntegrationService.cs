using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Application.Interfaces;

public interface IEISIntegrationService
{
    Task<(bool IsSuccessful, string? Response, string? ErrorMessage)> ExecuteAsync(
        object mappedData,
        FeedType feedType,
        CancellationToken cancellationToken = default);

    Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default);
}
