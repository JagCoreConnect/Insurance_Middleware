using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Domain.Models;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga.Handlers;

public class MapFeedHandler : IHandleMessages<MapFeedCommand>
{
    private readonly IMappingService _mappingService;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<MapFeedHandler> _logger;

    public MapFeedHandler(
        IMappingService mappingService,
        IFeedProcessingLogRepository feedRepository,
        ILogger<MapFeedHandler> logger)
    {
        _mappingService = mappingService;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(MapFeedCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Mapping feed {FeedIdentifier}", message.FeedIdentifier);

        try
        {
            var enrichedData = JsonSerializer.Deserialize<EnrichedFeedData>(message.EnrichedDataJson);
            if (enrichedData == null)
            {
                throw new InvalidOperationException("Failed to deserialize enriched data");
            }

            var feedType = (FeedType)message.FeedType;
            var mappedData = await _mappingService.MapToEISFormatAsync(enrichedData, feedType, context.CancellationToken);

            var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
            if (feed != null)
            {
                feed.Status = ProcessingStatus.Mapped;
                feed.MappedData = JsonSerializer.Serialize(mappedData, JsonSerializationOptions.Default);
                await _feedRepository.UpdateAsync(feed);
                await _feedRepository.SaveChangesAsync();
            }

            var mappingEvent = new MappingCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = true,
                MappedDataJson = JsonSerializer.Serialize(mappedData, JsonSerializationOptions.Default),
                FeedType = message.FeedType,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(mappingEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Mapping failed for feed {FeedIdentifier}", message.FeedIdentifier);

            var mappingEvent = new MappingCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = false,
                MappedDataJson = string.Empty,
                FeedType = message.FeedType,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(mappingEvent);
        }
    }
}
