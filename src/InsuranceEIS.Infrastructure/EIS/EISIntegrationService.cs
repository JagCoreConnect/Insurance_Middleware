using System.Net.Http.Json;
using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Infrastructure.Configuration;
using InsuranceEIS.Infrastructure.EIS.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsuranceEIS.Infrastructure.EIS;

public class EISIntegrationService : IEISIntegrationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<EISIntegrationService> _logger;
    private readonly EISSettings _settings;

    public EISIntegrationService(
        IHttpClientFactory httpClientFactory,
        ILogger<EISIntegrationService> logger,
        IOptions<EISSettings> settings)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task<(bool IsSuccessful, string? Response, string? ErrorMessage)> ExecuteAsync(
        object mappedData,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = GetEndpointForFeedType(feedType);
            if (string.IsNullOrEmpty(endpoint))
            {
                return (false, null, $"No endpoint configured for feed type {feedType}");
            }

            var httpClient = _httpClientFactory.CreateClient("EISClient");

            _logger.LogInformation("Executing EIS integration for feed type {FeedType} to endpoint {Endpoint}",
                feedType, endpoint);

            var response = await httpClient.PostAsJsonAsync(endpoint, mappedData, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var eisResponse = await response.Content.ReadFromJsonAsync<EISResponse>(cancellationToken);
                var responseJson = JsonSerializer.Serialize(eisResponse, JsonSerializationOptions.Default);

                _logger.LogInformation("EIS integration successful for feed type {FeedType}", feedType);
                return (true, responseJson, null);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("EIS integration failed with status {StatusCode}: {Error}",
                    response.StatusCode, errorContent);
                return (false, null, $"EIS API returned {response.StatusCode}: {errorContent}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EIS integration exception for feed type {FeedType}", feedType);
            return (false, null, ex.Message);
        }
    }

    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient("EISClient");
            var healthEndpoint = _settings.Endpoints.GetValueOrDefault("Health", "/health");

            var response = await httpClient.GetAsync(healthEndpoint, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EIS health check failed");
            return false;
        }
    }

    private string? GetEndpointForFeedType(FeedType feedType)
    {
        return feedType switch
        {
            FeedType.Policy => _settings.Endpoints.GetValueOrDefault("Policy"),
            FeedType.Billing => _settings.Endpoints.GetValueOrDefault("Billing"),
            FeedType.Claims => _settings.Endpoints.GetValueOrDefault("Claims"),
            FeedType.Payment => _settings.Endpoints.GetValueOrDefault("Payment"),
            _ => null
        };
    }
}
