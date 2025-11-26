using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga.Handlers;

public class EnrichFeedHandler : IHandleMessages<EnrichFeedCommand>
{
    private readonly IDataEnrichmentService _enrichmentService;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<EnrichFeedHandler> _logger;

    public EnrichFeedHandler(
        IDataEnrichmentService enrichmentService,
        IFeedProcessingLogRepository feedRepository,
        ILogger<EnrichFeedHandler> logger)
    {
        _enrichmentService = enrichmentService;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(EnrichFeedCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Enriching feed {FeedIdentifier}", message.FeedIdentifier);

        try
        {
            var enrichedData = await _enrichmentService.EnrichAsync(
                message.FeedIdentifier,
                message.ParsedData,
                context.CancellationToken);

            var isValid = await _enrichmentService.ValidateEnrichedDataAsync(enrichedData, context.CancellationToken);

            var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
            if (feed != null)
            {
                feed.Status = ProcessingStatus.Enriched;
                feed.EnrichedData = JsonSerializer.Serialize(enrichedData, JsonSerializationOptions.Default);
                await _feedRepository.UpdateAsync(feed);
                await _feedRepository.SaveChangesAsync();
            }

            var enrichmentEvent = new EnrichmentCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = isValid,
                EnrichedDataJson = JsonSerializer.Serialize(enrichedData, JsonSerializationOptions.Default),
                Warnings = new List<string>(),
                CorrelationId = message.CorrelationId
            };

            await context.Publish(enrichmentEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Enrichment failed for feed {FeedIdentifier}", message.FeedIdentifier);

            var enrichmentEvent = new EnrichmentCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = false,
                EnrichedDataJson = string.Empty,
                Warnings = new List<string> { ex.Message },
                CorrelationId = message.CorrelationId
            };

            await context.Publish(enrichmentEvent);
        }
    }
}
