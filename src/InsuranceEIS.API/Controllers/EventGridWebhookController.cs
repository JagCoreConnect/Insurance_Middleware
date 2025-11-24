// =============================================================================
// EventGridWebhookController - Azure Event Grid Webhook Receiver
// =============================================================================
// This controller receives webhook notifications from Azure Event Grid when
// files are uploaded to Azure Data Lake Storage Gen2. It handles:
//
// 1. Subscription Validation (Event Grid handshake)
// 2. Blob Created Events (triggers batch processing)
// 3. CloudEvents schema support (Azure Event Grid native format)
//
// SECURITY:
// - Validates Event Grid subscription validation requests
// - Validates blob path patterns before processing
// - Does NOT require API key auth (Event Grid uses its own validation)
// =============================================================================

using Azure.Messaging.EventGrid;
using Azure.Messaging.EventGrid.SystemEvents;
using InsuranceEIS.Messages.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NServiceBus;
using System.Text.Json;

namespace InsuranceEIS.API.Controllers;

/// <summary>
/// Webhook controller for receiving Azure Event Grid notifications
/// </summary>
[ApiController]
[Route("api/webhooks/eventgrid")]
[AllowAnonymous] // Event Grid uses subscription validation, not API keys
public class EventGridWebhookController : ControllerBase
{
    private readonly IMessageSession _messageSession;
    private readonly ILogger<EventGridWebhookController> _logger;
    private readonly IConfiguration _configuration;

    // Configuration keys for blob path validation
    private const string ConfigKeyAllowedContainers = "AzureDataLake:AllowedContainers";
    private const string ConfigKeyAllowedPathPatterns = "AzureDataLake:AllowedPathPatterns";

    public EventGridWebhookController(
        IMessageSession messageSession,
        ILogger<EventGridWebhookController> logger,
        IConfiguration configuration)
    {
        _messageSession = messageSession;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Main webhook endpoint for Event Grid events
    /// Handles both subscription validation and blob events
    /// </summary>
    [HttpPost]
    [Consumes("application/json", "application/cloudevents+json")]
    public async Task<IActionResult> HandleEventGridEvents()
    {
        try
        {
            // Read the request body
            using var reader = new StreamReader(Request.Body);
            var requestBody = await reader.ReadToEndAsync();

            _logger.LogDebug("Received Event Grid webhook: {Body}", requestBody);

            // Check if this is an Event Grid subscription validation request
            // Event Grid sends this when you first set up the subscription
            if (Request.Headers.TryGetValue("aeg-event-type", out var eventType))
            {
                if (eventType == "SubscriptionValidation")
                {
                    return await HandleSubscriptionValidation(requestBody);
                }
            }

            // Parse as Event Grid events
            var events = EventGridEvent.ParseMany(BinaryData.FromString(requestBody));

            foreach (var eventGridEvent in events)
            {
                _logger.LogInformation(
                    "Processing Event Grid event: Type={EventType}, Subject={Subject}, Id={EventId}",
                    eventGridEvent.EventType,
                    eventGridEvent.Subject,
                    eventGridEvent.Id);

                // Handle subscription validation (CloudEvents format)
                if (eventGridEvent.EventType == "Microsoft.EventGrid.SubscriptionValidationEvent")
                {
                    return await HandleSubscriptionValidationEvent(eventGridEvent);
                }

                // Handle blob created events
                if (eventGridEvent.EventType == "Microsoft.Storage.BlobCreated")
                {
                    await HandleBlobCreatedEvent(eventGridEvent);
                }
                else
                {
                    _logger.LogWarning("Unhandled event type: {EventType}", eventGridEvent.EventType);
                }
            }

            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Event Grid webhook");
            // Return 200 to prevent Event Grid from retrying
            // We handle errors internally and log them
            return Ok();
        }
    }

    /// <summary>
    /// Handle Event Grid subscription validation (initial handshake)
    /// </summary>
    private async Task<IActionResult> HandleSubscriptionValidation(string requestBody)
    {
        try
        {
            var events = EventGridEvent.ParseMany(BinaryData.FromString(requestBody));
            var validationEvent = events.FirstOrDefault();

            if (validationEvent == null)
            {
                _logger.LogWarning("No validation event found in subscription validation request");
                return BadRequest("Invalid validation request");
            }

            var validationData = validationEvent.Data.ToObjectFromJson<SubscriptionValidationEventData>();

            if (validationData?.ValidationCode == null)
            {
                _logger.LogWarning("Validation code not found in subscription validation request");
                return BadRequest("Validation code not found");
            }

            _logger.LogInformation(
                "Event Grid subscription validation successful. ValidationCode={ValidationCode}",
                validationData.ValidationCode);

            // Return the validation response to complete the handshake
            return Ok(new SubscriptionValidationResponse
            {
                ValidationResponse = validationData.ValidationCode
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling subscription validation");
            return BadRequest("Error processing validation request");
        }
    }

    /// <summary>
    /// Handle subscription validation as an EventGridEvent
    /// </summary>
    private async Task<IActionResult> HandleSubscriptionValidationEvent(EventGridEvent eventGridEvent)
    {
        var validationData = eventGridEvent.Data.ToObjectFromJson<SubscriptionValidationEventData>();

        if (validationData?.ValidationCode == null)
        {
            _logger.LogWarning("Validation code not found in validation event");
            return BadRequest("Validation code not found");
        }

        _logger.LogInformation(
            "Event Grid subscription validation via event. ValidationCode={ValidationCode}",
            validationData.ValidationCode);

        return Ok(new SubscriptionValidationResponse
        {
            ValidationResponse = validationData.ValidationCode
        });
    }

    /// <summary>
    /// Handle blob created events from Azure Data Lake Storage Gen2
    /// </summary>
    private async Task HandleBlobCreatedEvent(EventGridEvent eventGridEvent)
    {
        try
        {
            var blobData = eventGridEvent.Data.ToObjectFromJson<StorageBlobCreatedEventData>();

            if (blobData == null)
            {
                _logger.LogWarning("Unable to deserialize blob created event data");
                return;
            }

            _logger.LogInformation(
                "Blob created: URL={Url}, Size={Size}, ContentType={ContentType}",
                blobData.Url,
                blobData.ContentLength,
                blobData.ContentType);

            // Extract container and blob path from URL
            var (containerName, blobPath) = ParseBlobUrl(blobData.Url);

            // Validate this is a blob we should process
            if (!ShouldProcessBlob(containerName, blobPath, blobData.ContentType))
            {
                _logger.LogInformation(
                    "Skipping blob - does not match processing criteria. Container={Container}, Path={Path}",
                    containerName, blobPath);
                return;
            }

            // Create and publish the BillableFeedReceivedEvent
            var batchId = Guid.NewGuid();
            var feedEvent = new BillableFeedReceivedEvent
            {
                BatchId = batchId,
                CorrelationId = ExtractCorrelationId(blobPath) ?? batchId.ToString(),
                BlobUrl = blobData.Url,
                ContainerName = containerName,
                BlobPath = blobPath,
                FileSizeBytes = blobData.ContentLength ?? 0,
                ContentType = blobData.ContentType ?? "application/xml",
                SourceSystem = ExtractSourceSystem(eventGridEvent.Subject),
                FileCreatedAt = eventGridEvent.EventTime.UtcDateTime,
                ReceivedAt = DateTime.UtcNow,
                EventGridEventId = eventGridEvent.Id
            };

            // Publish to NServiceBus to trigger BatchCoordinatorSaga
            await _messageSession.Publish(feedEvent);

            _logger.LogInformation(
                "Published BillableFeedReceivedEvent: BatchId={BatchId}, BlobUrl={BlobUrl}",
                batchId, blobData.Url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling blob created event for {Subject}", eventGridEvent.Subject);
            throw; // Re-throw to be caught by outer handler
        }
    }

    /// <summary>
    /// Parse blob URL to extract container and path
    /// </summary>
    private (string containerName, string blobPath) ParseBlobUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var segments = uri.AbsolutePath.TrimStart('/').Split('/', 2);

            var container = segments.Length > 0 ? segments[0] : string.Empty;
            var path = segments.Length > 1 ? segments[1] : string.Empty;

            return (container, path);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to parse blob URL: {Url}", url);
            return (string.Empty, string.Empty);
        }
    }

    /// <summary>
    /// Determine if this blob should be processed based on configuration
    /// </summary>
    private bool ShouldProcessBlob(string containerName, string blobPath, string? contentType)
    {
        // Check content type (expect XML)
        if (!string.IsNullOrEmpty(contentType) &&
            !contentType.Contains("xml", StringComparison.OrdinalIgnoreCase) &&
            !contentType.Contains("octet-stream", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Check allowed containers (from configuration)
        var allowedContainers = _configuration.GetSection(ConfigKeyAllowedContainers).Get<string[]>()
            ?? new[] { "billable-feeds", "billing-data" };

        if (!allowedContainers.Any(c => c.Equals(containerName, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        // Check path patterns (from configuration)
        var allowedPatterns = _configuration.GetSection(ConfigKeyAllowedPathPatterns).Get<string[]>()
            ?? new[] { "*.xml", "billable/*.xml", "feeds/*.xml" };

        // Simple pattern matching (can be enhanced with regex)
        return allowedPatterns.Any(pattern => MatchesPattern(blobPath, pattern));
    }

    /// <summary>
    /// Simple glob-like pattern matching
    /// </summary>
    private bool MatchesPattern(string path, string pattern)
    {
        // Handle simple wildcard patterns
        if (pattern == "*" || pattern == "*.xml")
        {
            return path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);
        }

        // Handle folder/*.xml patterns
        if (pattern.EndsWith("*.xml"))
        {
            var folder = pattern.Replace("*.xml", "");
            return path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) &&
                   path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);
        }

        // Direct match
        return path.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Extract correlation ID from blob path if present
    /// Expected format: feeds/CORRELATION-ID/filename.xml
    /// </summary>
    private string? ExtractCorrelationId(string blobPath)
    {
        try
        {
            var segments = blobPath.Split('/');
            if (segments.Length >= 2)
            {
                // Try to find a GUID-like segment
                foreach (var segment in segments)
                {
                    if (Guid.TryParse(segment, out _))
                    {
                        return segment;
                    }
                }
            }
            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Extract source system from event subject
    /// </summary>
    private string? ExtractSourceSystem(string subject)
    {
        // Subject format: /blobServices/default/containers/{container}/blobs/{path}
        // Try to extract meaningful source info
        if (subject.Contains("containers/"))
        {
            var parts = subject.Split("containers/");
            if (parts.Length > 1)
            {
                var afterContainers = parts[1];
                var containerEnd = afterContainers.IndexOf('/');
                if (containerEnd > 0)
                {
                    return afterContainers.Substring(0, containerEnd);
                }
            }
        }
        return null;
    }
}

/// <summary>
/// Response model for Event Grid subscription validation
/// </summary>
public class SubscriptionValidationResponse
{
    public string ValidationResponse { get; set; } = string.Empty;
}
