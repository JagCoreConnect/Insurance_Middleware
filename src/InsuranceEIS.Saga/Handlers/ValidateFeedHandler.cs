using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga.Handlers;

public class ValidateFeedHandler : IHandleMessages<ValidateFeedCommand>
{
    private readonly IXmlParserService _xmlParser;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<ValidateFeedHandler> _logger;

    public ValidateFeedHandler(
        IXmlParserService xmlParser,
        IFeedProcessingLogRepository feedRepository,
        ILogger<ValidateFeedHandler> logger)
    {
        _xmlParser = xmlParser;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    public async Task Handle(ValidateFeedCommand message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Validating feed {FeedIdentifier}", message.FeedIdentifier);

        var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);
        if (feed == null)
        {
            _logger.LogError("Feed not found: {FeedId}", message.FeedProcessingLogId);
            return;
        }

        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(
            message.RawXmlContent,
            feed.FeedType,
            context.CancellationToken);

        feed.Status = isValid ? ProcessingStatus.Validated : ProcessingStatus.Failed;
        await _feedRepository.UpdateAsync(feed);
        await _feedRepository.SaveChangesAsync();

        var validationEvent = new ValidationCompletedEvent
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            IsValid = isValid,
            ValidationErrors = errors,
            ParsedData = parsedData,
            CorrelationId = message.CorrelationId
        };

        await context.Publish(validationEvent);
    }
}
