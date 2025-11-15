// =============================================================================
// FeedController - REST API for Insurance Feed Submission and Status Tracking
// =============================================================================
// This controller provides the main HTTP entry points for the Insurance EIS
// Integration System:
//
// POST /api/feed         - Submit a new insurance feed for processing
// GET  /api/feed/{id}    - Query the processing status of a feed
//
// The controller acts as a thin orchestrator that:
// 1. Receives XML feeds via HTTP POST
// 2. Identifies the feed type (Policy, Billing, Claims, etc.)
// 3. Creates a processing log in the database
// 4. Publishes a FeedReceivedEvent to start the NServiceBus saga
// 5. Returns an HTTP 202 Accepted response immediately (async processing)
// =============================================================================

using InsuranceEIS.API.Models;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Entities;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Messages.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NServiceBus;

namespace InsuranceEIS.API.Controllers;

/// <summary>
/// REST API controller for submitting insurance feeds and querying processing status
/// Requires API key authentication via X-API-Key header
/// </summary>
[Authorize] // Require API key authentication for all endpoints
[ApiController]
[Route("api/[controller]")]
public class FeedController : ControllerBase
{
    private readonly IMessageSession _messageSession;           // NServiceBus message session for publishing events
    private readonly IXmlParserService _xmlParser;              // Service for parsing and identifying XML feed types
    private readonly IXsdValidationService _xsdValidator;       // XSD schema validation service
    private readonly IFeedProcessingLogRepository _feedRepository;  // Repository for feed processing logs
    private readonly ILogger<FeedController> _logger;           // Structured logger

    /// <summary>
    /// Constructor with dependency injection
    /// </summary>
    public FeedController(
        IMessageSession messageSession,
        IXmlParserService xmlParser,
        IXsdValidationService xsdValidator,
        IFeedProcessingLogRepository feedRepository,
        ILogger<FeedController> logger)
    {
        _messageSession = messageSession;
        _xmlParser = xmlParser;
        _xsdValidator = xsdValidator;
        _feedRepository = feedRepository;
        _logger = logger;
    }

    /// <summary>
    /// Submit a new insurance feed for asynchronous processing
    /// </summary>
    /// <param name="request">Request containing XML feed content and optional feed identifier</param>
    /// <returns>HTTP 202 Accepted with feed identifier and processing status</returns>
    /// <remarks>
    /// This endpoint follows the async processing pattern:
    /// 1. Validates input using FluentValidation (automatic)
    /// 2. Identifies the feed type from XML root element
    /// 3. Validates XML against XSD schema for feed type
    /// 4. Creates a FeedProcessingLog record with status "Received"
    /// 5. Publishes a FeedReceivedEvent to Azure Service Bus
    /// 6. Returns immediately with HTTP 202 Accepted
    ///
    /// The actual processing happens asynchronously via the NServiceBus saga.
    /// Clients should poll the GET /api/feed/{id} endpoint to check status.
    ///
    /// SECURITY:
    /// - Requires valid API key in X-API-Key header
    /// - FluentValidation prevents XXE attacks and oversized payloads
    /// - XSD validation ensures XML conforms to expected schema
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SubmitFeed([FromBody] SubmitFeedRequest request)
    {
        try
        {
            // -------------------------------------------------------------------------
            // STEP 1: FluentValidation (Automatic via middleware)
            // -------------------------------------------------------------------------
            // FluentValidation automatically validates:
            // - XML content is not empty
            // - XML content size < 10 MB
            // - XML is well-formed
            // - No dangerous XML patterns (DOCTYPE, ENTITY, etc.)
            // - Feed identifier format (if provided)
            //
            // If validation fails, returns 400 Bad Request automatically

            // -------------------------------------------------------------------------
            // STEP 2: Identify Feed Type
            // -------------------------------------------------------------------------
            // Parse the XML to determine feed type (Policy, Billing, Claims, etc.)
            // This is done by examining the XML root element name
            var feedType = _xmlParser.IdentifyFeedType(request.XmlContent);
            if (feedType == FeedType.Unknown)
            {
                _logger.LogWarning("Unable to identify feed type from XML content. Client: {ClientName}",
                    User.Identity?.Name ?? "Unknown");
                return BadRequest("Unable to identify feed type from XML content");
            }

            // -------------------------------------------------------------------------
            // STEP 2a: XSD Schema Validation
            // -------------------------------------------------------------------------
            // Validate XML against XSD schema for this feed type
            // This ensures the XML structure matches expected format
            var (isValidSchema, schemaErrors) = await _xsdValidator.ValidateAsync(request.XmlContent, feedType);
            if (!isValidSchema)
            {
                _logger.LogWarning("XSD validation failed for feed type {FeedType}. Errors: {Errors}. Client: {ClientName}",
                    feedType, string.Join("; ", schemaErrors), User.Identity?.Name ?? "Unknown");

                return BadRequest(new
                {
                    error = "XSD validation failed",
                    feedType = feedType.ToString(),
                    validationErrors = schemaErrors
                });
            }

            // -------------------------------------------------------------------------
            // STEP 3: Generate or Use Feed Identifier
            // -------------------------------------------------------------------------
            // Use provided identifier or generate a new GUID
            // This identifier is used to track the feed throughout its lifecycle
            var feedIdentifier = request.FeedIdentifier ?? Guid.NewGuid().ToString();

            // -------------------------------------------------------------------------
            // STEP 4: Create Processing Log
            // -------------------------------------------------------------------------
            // Create a database record to track this feed's processing lifecycle
            // Status starts as "Received" and will be updated by the saga
            var feedLog = new FeedProcessingLog
            {
                FeedIdentifier = feedIdentifier,
                FeedType = feedType,
                Status = ProcessingStatus.Received,  // Initial status
                ReceivedAt = DateTime.UtcNow,
                RawXmlContent = request.XmlContent   // Store original XML for audit/retry
            };

            // Persist the feed log to database
            await _feedRepository.AddAsync(feedLog);
            await _feedRepository.SaveChangesAsync();

            // -------------------------------------------------------------------------
            // STEP 5: Publish FeedReceivedEvent
            // -------------------------------------------------------------------------
            // Publish an event to Azure Service Bus to start the saga workflow
            // The ProcessInsuranceFeedSaga will handle this event and begin processing
            var feedReceivedEvent = new FeedReceivedEvent
            {
                FeedProcessingLogId = feedLog.Id,         // Database record ID
                FeedIdentifier = feedIdentifier,          // Business identifier
                FeedType = (int)feedType,                 // Enum as integer for serialization
                RawXmlContent = request.XmlContent,       // Include XML in event
                ReceivedAt = DateTime.UtcNow,
                CorrelationId = Guid.NewGuid()            // For distributed tracing
            };

            // Publish event (asynchronous - does not wait for processing)
            await _messageSession.Publish(feedReceivedEvent);

            _logger.LogInformation("Feed {FeedIdentifier} submitted successfully", feedIdentifier);

            // -------------------------------------------------------------------------
            // STEP 6: Return HTTP 202 Accepted
            // -------------------------------------------------------------------------
            // Return immediately with accepted status
            // The saga will process the feed asynchronously
            return Accepted(new
            {
                feedIdentifier,
                feedType = feedType.ToString(),
                status = "Processing",                     // Indicates async processing started
                feedProcessingLogId = feedLog.Id           // For internal tracking
            });
        }
        catch (Exception ex)
        {
            // Log exception with structured logging
            _logger.LogError(ex, "Error submitting feed");
            return StatusCode(500, "Internal server error processing feed");
        }
    }

    /// <summary>
    /// Get the current processing status of a feed
    /// </summary>
    /// <param name="feedIdentifier">The unique identifier of the feed</param>
    /// <returns>HTTP 200 OK with feed status details, or HTTP 404 if not found</returns>
    /// <remarks>
    /// This endpoint allows clients to poll for the current status of a feed.
    ///
    /// Possible status values:
    /// - Received: Feed has been received but not yet processed
    /// - Validating: Feed is being validated
    /// - Enriching: Data is being enriched from parent company SDK
    /// - Mapping: Data is being mapped to EIS format
    /// - Executing: Being sent to EIS API
    /// - Completed: Successfully processed
    /// - Failed: Processing failed (see errorDetails)
    /// - Retrying: Being retried after transient failure
    /// </remarks>
    [HttpGet("{feedIdentifier}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFeedStatus(string feedIdentifier)
    {
        // Query database for feed by identifier
        var feed = await _feedRepository.GetByFeedIdentifierAsync(feedIdentifier);

        // Return 404 if feed not found
        if (feed == null)
        {
            return NotFound($"Feed {feedIdentifier} not found");
        }

        // Return feed status details
        return Ok(new
        {
            feedIdentifier = feed.FeedIdentifier,
            feedType = feed.FeedType.ToString(),         // e.g., "Policy", "Billing"
            status = feed.Status.ToString(),             // Current processing status
            receivedAt = feed.ReceivedAt,                // When feed was first received
            completedAt = feed.CompletedAt,              // When processing completed (null if still processing)
            retryCount = feed.RetryCount,                // Number of retry attempts
            errorDetails = feed.ErrorDetails             // Error message if failed (null if successful)
        });
    }
}
