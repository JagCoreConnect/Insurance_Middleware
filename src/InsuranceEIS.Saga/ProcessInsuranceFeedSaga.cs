// =============================================================================
// ProcessInsuranceFeedSaga - NServiceBus Saga Orchestrator
// =============================================================================
// This saga orchestrates the entire insurance feed processing workflow using
// the Saga Pattern for long-running distributed transactions.
//
// WHAT IS A SAGA?
// A saga is a sequence of local transactions where each transaction updates
// data within a single service and publishes messages to trigger the next step.
// If a step fails, the saga executes compensating transactions to undo the
// impact of the preceding transactions.
//
// PROCESSING WORKFLOW (5 Stages):
// 1. VALIDATE  (60s timeout)  - Parse XML and validate required fields
// 2. ENRICH    (180s timeout) - Call parent company SDK for additional data
// 3. MAP       (60s timeout)  - Transform to EIS format using DB mappings
// 4. EXECUTE   (300s timeout) - POST to EIS API
// 5. COMPLETE                 - Update database and mark feed as done
//
// KEY FEATURES:
// - Persistent state across service restarts (SQL Server persistence)
// - Automatic timeout handling for each stage
// - Retry logic for transient failures (exponential backoff)
// - Correlation across all messages using FeedProcessingLogId
// - Audit trail in saga state
// - NO FEED-TYPE-SPECIFIC CODE (fully generic!)
//
// EXTENSIBILITY:
// This saga never needs to be modified when adding new feed types.
// The ProcessorFactory and generic handlers handle all feed-specific logic.
// =============================================================================

using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using InsuranceEIS.Messages.Timeouts;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga;

/// <summary>
/// Saga orchestrator for insurance feed processing workflow
/// Implements NServiceBus Saga pattern for long-running distributed transactions
/// </summary>
/// <remarks>
/// SAGA LIFECYCLE:
/// - Saga is created when FeedReceivedEvent is published
/// - Saga state is persisted to SQL Server after each message
/// - Saga completes when MarkAsComplete() is called
/// - Saga automatically cleans up after completion
///
/// MESSAGE HANDLERS IMPLEMENTED:
/// - IAmStartedByMessages<FeedReceivedEvent> - Starts the saga
/// - IHandleMessages<ValidationCompletedEvent> - Validation result
/// - IHandleMessages<EnrichmentCompletedEvent> - Enrichment result
/// - IHandleMessages<MappingCompletedEvent> - Mapping result
/// - IHandleMessages<EISExecutionCompletedEvent> - Execution result
/// - IHandleMessages<ProcessingFailedEvent> - Failure handling & retry
/// - IHandleTimeouts<ProcessingTimeout> - Timeout handling
/// </remarks>
public class ProcessInsuranceFeedSaga : Saga<ProcessInsuranceFeedSagaData>,
    IAmStartedByMessages<FeedReceivedEvent>,           // Starts saga when feed received
    IHandleMessages<ValidationCompletedEvent>,          // Handle validation result
    IHandleMessages<EnrichmentCompletedEvent>,          // Handle enrichment result
    IHandleMessages<MappingCompletedEvent>,             // Handle mapping result
    IHandleMessages<EISExecutionCompletedEvent>,        // Handle EIS execution result
    IHandleMessages<ProcessingFailedEvent>,             // Handle failures & retries
    IHandleTimeouts<ProcessingTimeout>                  // Handle stage timeouts
{
    private readonly ILogger<ProcessInsuranceFeedSaga> _logger;

    public ProcessInsuranceFeedSaga(ILogger<ProcessInsuranceFeedSaga> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Configure how NServiceBus correlates incoming messages to saga instances
    /// </summary>
    /// <remarks>
    /// CORRELATION:
    /// All messages are correlated using FeedProcessingLogId (GUID).
    /// This ensures messages for the same feed are routed to the same saga instance.
    ///
    /// NServiceBus uses this mapping to:
    /// 1. Find existing saga instance when message arrives
    /// 2. Create new saga instance if none exists (for FeedReceivedEvent)
    /// 3. Ensure thread-safe access to saga state
    /// </remarks>
    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<ProcessInsuranceFeedSagaData> mapper)
    {
        // Map saga's FeedProcessingLogId property to the same property in all message types
        mapper.MapSaga(saga => saga.FeedProcessingLogId)
            .ToMessage<FeedReceivedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<ValidationCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<EnrichmentCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<MappingCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<EISExecutionCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<ProcessingFailedEvent>(msg => msg.FeedProcessingLogId);
    }

    /// <summary>
    /// STAGE 1: Start saga and initiate validation
    /// </summary>
    /// <remarks>
    /// This is the entry point that starts the entire workflow.
    /// Called when FeedReceivedEvent is published by FeedController.
    ///
    /// ACTIONS:
    /// 1. Initialize saga state with feed details
    /// 2. Set 60-second timeout for validation stage
    /// 3. Send ValidateFeedCommand to start validation
    /// </remarks>
    public async Task Handle(FeedReceivedEvent message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Saga started for feed {FeedIdentifier}", message.FeedIdentifier);

        // Initialize saga state
        Data.FeedProcessingLogId = message.FeedProcessingLogId;
        Data.FeedIdentifier = message.FeedIdentifier;
        Data.FeedType = message.FeedType;
        Data.ReceivedAt = message.ReceivedAt;
        Data.CurrentStatus = ProcessingStatus.Received;

        // Set timeout for validation stage (60 seconds)
        // If validation doesn't complete in 60s, Timeout() method will be called
        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromSeconds(60), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Validation",
            TimeoutAt = DateTime.UtcNow.AddSeconds(60)
        });

        // Send command to GenericValidateFeedHandler
        // Handler will use ProcessorFactory to get appropriate validation processor
        var validateCommand = new ValidateFeedCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            RawXmlContent = message.RawXmlContent,
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(validateCommand);  // SendLocal = send to this same endpoint
    }

    /// <summary>
    /// STAGE 2: Handle validation result and initiate enrichment
    /// </summary>
    /// <remarks>
    /// Called when GenericValidateFeedHandler publishes ValidationCompletedEvent.
    ///
    /// SUCCESS PATH:
    /// 1. Store parsed data in saga state
    /// 2. Set 180-second timeout for enrichment
    /// 3. Send EnrichFeedCommand
    ///
    /// FAILURE PATH:
    /// - Call HandleFailure() with validation errors
    /// - Mark as permanent error (no retry)
    /// </remarks>
    public async Task Handle(ValidationCompletedEvent message, IMessageHandlerContext context)
    {
        // Check if validation failed
        if (!message.IsValid)
        {
            _logger.LogWarning("Validation failed for feed {FeedIdentifier}: {Errors}",
                message.FeedIdentifier, string.Join(", ", message.ValidationErrors));

            // Validation failures are permanent (not transient)
            // isTransient = false means it won't be retried
            await HandleFailure(context, "Validation", string.Join("; ", message.ValidationErrors), false);
            return;
        }

        _logger.LogInformation("Validation completed for feed {FeedIdentifier}", message.FeedIdentifier);

        // Update saga state
        Data.CurrentStatus = ProcessingStatus.Validated;
        Data.ParsedDataJson = JsonSerializer.Serialize(message.ParsedData, JsonSerializationOptions.Default);

        // Set timeout for enrichment stage (180 seconds = 3 minutes)
        // Enrichment may take longer due to parent company SDK calls
        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromMinutes(3), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Enrichment",
            TimeoutAt = DateTime.UtcNow.AddMinutes(3)
        });

        // Send command to GenericEnrichFeedHandler
        var enrichCommand = new EnrichFeedCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            ParsedData = message.ParsedData,
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(enrichCommand);
    }

    /// <summary>
    /// STAGE 3: Handle enrichment result and initiate mapping
    /// </summary>
    /// <remarks>
    /// Called when GenericEnrichFeedHandler publishes EnrichmentCompletedEvent.
    ///
    /// SUCCESS PATH:
    /// 1. Store enriched data in saga state
    /// 2. Capture any warnings (e.g., "cached data used")
    /// 3. Set 60-second timeout for mapping
    /// 4. Send MapFeedCommand
    ///
    /// FAILURE PATH:
    /// - Call HandleFailure() with enrichment error
    /// - Mark as transient error (may be retried)
    /// </remarks>
    public async Task Handle(EnrichmentCompletedEvent message, IMessageHandlerContext context)
    {
        // Check if enrichment failed
        if (!message.IsSuccessful)
        {
            _logger.LogWarning("Enrichment failed for feed {FeedIdentifier}", message.FeedIdentifier);

            // Enrichment failures are often transient (network issues, SDK timeout)
            // isTransient = true means it may be retried
            await HandleFailure(context, "Enrichment", "Enrichment process failed", true);
            return;
        }

        _logger.LogInformation("Enrichment completed for feed {FeedIdentifier}", message.FeedIdentifier);

        // Update saga state
        Data.CurrentStatus = ProcessingStatus.Enriched;
        Data.EnrichedDataJson = message.EnrichedDataJson;
        Data.Warnings.AddRange(message.Warnings);  // e.g., "Used cached data", "Partial enrichment"

        // Set timeout for mapping stage (60 seconds)
        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromSeconds(60), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Mapping",
            TimeoutAt = DateTime.UtcNow.AddSeconds(60)
        });

        // Send command to GenericMapFeedHandler
        var mapCommand = new MapFeedCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            EnrichedDataJson = message.EnrichedDataJson,
            FeedType = Data.FeedType,  // Pass feed type for database mapping lookup
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(mapCommand);
    }

    /// <summary>
    /// STAGE 4: Handle mapping result and initiate EIS execution
    /// </summary>
    /// <remarks>
    /// Called when GenericMapFeedHandler publishes MappingCompletedEvent.
    ///
    /// SUCCESS PATH:
    /// 1. Store mapped data in saga state
    /// 2. Set 300-second timeout for EIS execution
    /// 3. Send ExecuteEISIntegrationCommand
    ///
    /// FAILURE PATH:
    /// - Call HandleFailure() with mapping error
    /// - Mark as permanent error (configuration issue)
    /// </remarks>
    public async Task Handle(MappingCompletedEvent message, IMessageHandlerContext context)
    {
        // Check if mapping failed
        if (!message.IsSuccessful)
        {
            _logger.LogWarning("Mapping failed for feed {FeedIdentifier}", message.FeedIdentifier);

            // Mapping failures are usually permanent (missing field mappings in DB)
            await HandleFailure(context, "Mapping", "Mapping process failed", false);
            return;
        }

        _logger.LogInformation("Mapping completed for feed {FeedIdentifier}", message.FeedIdentifier);

        // Update saga state
        Data.CurrentStatus = ProcessingStatus.Mapped;
        Data.MappedDataJson = message.MappedDataJson;

        // Set timeout for execution stage (300 seconds = 5 minutes)
        // EIS API calls may take time, especially for large payloads
        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromMinutes(5), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Execution",
            TimeoutAt = DateTime.UtcNow.AddMinutes(5)
        });

        // Send command to GenericExecuteEISIntegrationHandler
        var executeCommand = new ExecuteEISIntegrationCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            MappedDataJson = message.MappedDataJson,
            FeedType = message.FeedType,  // Used to determine EIS endpoint
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(executeCommand);
    }

    /// <summary>
    /// STAGE 5: Handle EIS execution result and complete saga
    /// </summary>
    /// <remarks>
    /// Called when GenericExecuteEISIntegrationHandler publishes EISExecutionCompletedEvent.
    ///
    /// SUCCESS PATH:
    /// 1. Store EIS response in saga state
    /// 2. Mark saga as complete
    /// 3. Saga state persisted one final time
    /// 4. Saga instance deleted from database
    ///
    /// FAILURE PATH:
    /// - Call HandleFailure() with EIS error
    /// - Mark as transient error (may be retried)
    /// </remarks>
    public async Task Handle(EISExecutionCompletedEvent message, IMessageHandlerContext context)
    {
        // Check if EIS execution failed
        if (!message.IsSuccessful)
        {
            _logger.LogWarning("EIS execution failed for feed {FeedIdentifier}: {Error}",
                message.FeedIdentifier, message.ErrorMessage);

            // EIS failures are often transient (network, temporary EIS downtime)
            await HandleFailure(context, "Execution", message.ErrorMessage ?? "Unknown error", true);
            return;
        }

        _logger.LogInformation("EIS execution completed successfully for feed {FeedIdentifier}", message.FeedIdentifier);

        // Update saga state for final time
        Data.CurrentStatus = ProcessingStatus.Completed;
        Data.EISResponse = message.EISResponse;

        // Mark saga as complete
        // NServiceBus will:
        // 1. Persist final state to database
        // 2. Delete saga instance
        // 3. Clean up any pending timeouts
        MarkAsComplete();
    }

    /// <summary>
    /// Handle processing failures with retry logic
    /// </summary>
    /// <remarks>
    /// RETRY LOGIC:
    /// - Transient errors: Retry up to 3 times with exponential backoff (2s, 4s, 8s)
    /// - Permanent errors: Fail immediately without retry
    /// - After max retries: Mark feed as failed and complete saga
    ///
    /// TRANSIENT vs PERMANENT:
    /// Transient: Network errors, timeouts, temporary EIS unavailability
    /// Permanent: Validation errors, missing field mappings, business rule violations
    ///
    /// RETRY IMPLEMENTATION:
    /// Uses NServiceBus SendOptions.DelayDeliveryWith() for non-blocking delays.
    /// This releases the message processing thread immediately instead of blocking.
    /// </remarks>
    public async Task Handle(ProcessingFailedEvent message, IMessageHandlerContext context)
    {
        _logger.LogError("Processing failed for feed {FeedIdentifier} at step {Step}: {Reason}",
            message.FeedIdentifier, message.FailedStep, message.FailureReason);

        // Increment retry counter
        Data.RetryCount++;
        Data.LastRetryAt = DateTime.UtcNow;

        // Check if we should retry
        if (message.IsTransientError && Data.RetryCount < 3)
        {
            _logger.LogInformation("Attempting retry {RetryCount} for feed {FeedIdentifier} at step {Step}",
                Data.RetryCount, message.FeedIdentifier, message.FailedStep);

            // Exponential backoff: 2^1=2s, 2^2=4s, 2^3=8s
            var delay = TimeSpan.FromSeconds(Math.Pow(2, Data.RetryCount));

            // Resend the appropriate command based on which step failed
            // Use SendOptions with DelayDeliveryWith for non-blocking retry
            var sendOptions = new SendOptions();
            sendOptions.DelayDeliveryWith(delay);
            sendOptions.RouteToThisEndpoint();

            switch (message.FailedStep.ToLowerInvariant())
            {
                case "validation":
                    var validateCommand = new ValidateFeedCommand
                    {
                        FeedProcessingLogId = message.FeedProcessingLogId,
                        FeedIdentifier = message.FeedIdentifier,
                        RawXmlContent = string.Empty, // Will be loaded from database by handler
                        CorrelationId = message.CorrelationId
                    };
                    await context.Send(validateCommand, sendOptions);
                    break;

                case "enrichment":
                    if (!string.IsNullOrEmpty(Data.ParsedDataJson))
                    {
                        var enrichCommand = new EnrichFeedCommand
                        {
                            FeedProcessingLogId = message.FeedProcessingLogId,
                            FeedIdentifier = message.FeedIdentifier,
                            ParsedData = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(Data.ParsedDataJson) ?? new(),
                            CorrelationId = message.CorrelationId
                        };
                        await context.Send(enrichCommand, sendOptions);
                    }
                    break;

                case "mapping":
                    if (!string.IsNullOrEmpty(Data.EnrichedDataJson))
                    {
                        var mapCommand = new MapFeedCommand
                        {
                            FeedProcessingLogId = message.FeedProcessingLogId,
                            FeedIdentifier = message.FeedIdentifier,
                            EnrichedDataJson = Data.EnrichedDataJson,
                            FeedType = Data.FeedType,
                            CorrelationId = message.CorrelationId
                        };
                        await context.Send(mapCommand, sendOptions);
                    }
                    break;

                case "execution":
                    if (!string.IsNullOrEmpty(Data.MappedDataJson))
                    {
                        var executeCommand = new ExecuteEISIntegrationCommand
                        {
                            FeedProcessingLogId = message.FeedProcessingLogId,
                            FeedIdentifier = message.FeedIdentifier,
                            MappedDataJson = Data.MappedDataJson,
                            FeedType = Data.FeedType,
                            CorrelationId = message.CorrelationId
                        };
                        await context.Send(executeCommand, sendOptions);
                    }
                    break;

                default:
                    _logger.LogWarning("Unknown failed step {Step}, cannot retry", message.FailedStep);
                    Data.CurrentStatus = ProcessingStatus.Failed;
                    MarkAsComplete();
                    break;
            }
        }
        else
        {
            _logger.LogError("Max retries exceeded or permanent error for feed {FeedIdentifier}. Marking as failed.",
                message.FeedIdentifier);

            // Give up - mark as failed and complete saga
            Data.CurrentStatus = ProcessingStatus.Failed;
            MarkAsComplete();
        }
    }

    /// <summary>
    /// Handle timeout when a processing stage takes too long
    /// </summary>
    /// <remarks>
    /// TIMEOUT HANDLING:
    /// Each stage has a configured timeout:
    /// - Validation: 60 seconds
    /// - Enrichment: 180 seconds (3 minutes)
    /// - Mapping: 60 seconds
    /// - Execution: 300 seconds (5 minutes)
    ///
    /// If a stage doesn't complete within its timeout, this method is called.
    /// Timeouts are treated as transient errors and may be retried.
    /// </remarks>
    public async Task Timeout(ProcessingTimeout timeout, IMessageHandlerContext context)
    {
        _logger.LogWarning("Timeout occurred for feed {FeedIdentifier} at step {Step}",
            Data.FeedIdentifier, timeout.Step);

        // Treat timeout as transient error (may retry)
        await HandleFailure(context, timeout.Step, $"Timeout after waiting for {timeout.Step}", true);
    }

    /// <summary>
    /// Helper method to publish ProcessingFailedEvent
    /// </summary>
    /// <param name="context">Message context</param>
    /// <param name="step">Which stage failed (Validation, Enrichment, Mapping, Execution)</param>
    /// <param name="reason">Error message or reason for failure</param>
    /// <param name="isTransient">True if error is transient (network, timeout) and should be retried</param>
    private async Task HandleFailure(IMessageHandlerContext context, string step, string reason, bool isTransient)
    {
        // Create and publish failure event
        // This event is handled by the saga itself (circular)
        var failedEvent = new ProcessingFailedEvent
        {
            FeedProcessingLogId = Data.FeedProcessingLogId,
            FeedIdentifier = Data.FeedIdentifier,
            FailureReason = reason,
            FailedStep = step,
            IsTransientError = isTransient,
            RetryCount = Data.RetryCount,
            CorrelationId = Guid.NewGuid()
        };

        await context.Publish(failedEvent);
    }
}
