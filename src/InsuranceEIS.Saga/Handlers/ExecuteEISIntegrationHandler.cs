using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using Microsoft.Extensions.Logging;
using NServiceBus;
using System.Text.Json;

namespace InsuranceEIS.Saga.Handlers;

public class ExecuteEISIntegrationHandler : IHandleMessages<ExecuteEISIntegrationCommand>
{
    private readonly IEISIntegrationService _eisService;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<ExecuteEISIntegrationHandler> _logger;

    public ExecuteEISIntegrationHandler(
        IEISIntegrationService eisService,
        IFeedProcessingLogRepository feedRepository,
        ILogger<ExecuteEISIntegrationHandler> logger)
    {
        _eisService = eisService;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(ExecuteEISIntegrationCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Executing EIS integration for feed {FeedIdentifier}", message.FeedIdentifier);

        try
        {
            var mappedData = JsonSerializer.Deserialize<object>(message.MappedDataJson);
            if (mappedData == null)
            {
                throw new InvalidOperationException("Failed to deserialize mapped data");
            }

            var feedType = (FeedType)message.FeedType;
            var (isSuccessful, response, errorMessage) = await _eisService.ExecuteAsync(
                mappedData,
                feedType,
                context.CancellationToken);

            var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
            if (feed != null)
            {
                feed.Status = isSuccessful ? ProcessingStatus.Completed : ProcessingStatus.Failed;
                feed.EISResponse = response;
                feed.CompletedAt = DateTime.UtcNow;
                if (!isSuccessful)
                {
                    feed.ErrorDetails = errorMessage;
                }
                await _feedRepository.UpdateAsync(feed);
                await _feedRepository.SaveChangesAsync();
            }

            var executionEvent = new EISExecutionCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = isSuccessful,
                EISResponse = response,
                ErrorMessage = errorMessage,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(executionEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EIS integration execution failed for feed {FeedIdentifier}", message.FeedIdentifier);

            var executionEvent = new EISExecutionCompletedEvent
            {
                FeedProcessingLogId = message.FeedProcessingLogId,
                FeedIdentifier = message.FeedIdentifier,
                IsSuccessful = false,
                EISResponse = null,
                ErrorMessage = ex.Message,
                CorrelationId = message.CorrelationId
            };

            await context.Publish(executionEvent);
        }
    }
}
