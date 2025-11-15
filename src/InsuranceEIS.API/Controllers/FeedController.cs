using InsuranceEIS.API.Models;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Messages.Events;
using Microsoft.AspNetCore.Mvc;
using NServiceBus;

namespace InsuranceEIS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FeedController : ControllerBase
{
    private readonly IMessageSession _messageSession;
    private readonly IXmlParserService _xmlParser;
    private readonly IFeedProcessingLogRepository _feedRepository;
    private readonly ILogger<FeedController> _logger;

    public FeedController(
        IMessageSession messageSession,
        IXmlParserService xmlParser,
        IFeedProcessingLogRepository feedRepository,
        ILogger<FeedController> logger)
    {
        _messageSession = messageSession;
        _xmlParser = xmlParser;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitFeed([FromBody] SubmitFeedRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.XmlContent))
            {
                return BadRequest("XML content is required");
            }

            var feedType = _xmlParser.IdentifyFeedType(request.XmlContent);
            if (feedType == FeedType.Unknown)
            {
                return BadRequest("Unable to identify feed type from XML content");
            }

            var feedIdentifier = request.FeedIdentifier ?? Guid.NewGuid().ToString();

            var feedLog = new FeedProcessingLog
            {
                FeedIdentifier = feedIdentifier,
                FeedType = feedType,
                Status = ProcessingStatus.Received,
                ReceivedAt = DateTime.UtcNow,
                RawXmlContent = request.XmlContent
            };

            await _feedRepository.AddAsync(feedLog);
            await _feedRepository.SaveChangesAsync();

            var feedReceivedEvent = new FeedReceivedEvent
            {
                FeedProcessingLogId = feedLog.Id,
                FeedIdentifier = feedIdentifier,
                FeedType = (int)feedType,
                RawXmlContent = request.XmlContent,
                ReceivedAt = DateTime.UtcNow,
                CorrelationId = Guid.NewGuid()
            };

            await _messageSession.Publish(feedReceivedEvent);

            _logger.LogInformation("Feed {FeedIdentifier} submitted successfully", feedIdentifier);

            return Accepted(new
            {
                feedIdentifier,
                feedType = feedType.ToString(),
                status = "Processing",
                feedProcessingLogId = feedLog.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting feed");
            return StatusCode(500, "Internal server error processing feed");
        }
    }

    [HttpGet("{feedIdentifier}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFeedStatus(string feedIdentifier)
    {
        var feed = await _feedRepository.GetByFeedIdentifierAsync(feedIdentifier);

        if (feed == null)
        {
            return NotFound($"Feed {feedIdentifier} not found");
        }

        return Ok(new
        {
            feedIdentifier = feed.FeedIdentifier,
            feedType = feed.FeedType.ToString(),
            status = feed.Status.ToString(),
            receivedAt = feed.ReceivedAt,
            completedAt = feed.CompletedAt,
            retryCount = feed.RetryCount,
            errorDetails = feed.ErrorDetails
        });
    }
}
