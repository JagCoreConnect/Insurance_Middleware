using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using InsuranceEIS.Messages.Timeouts;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga;

public class ProcessInsuranceFeedSaga : Saga<ProcessInsuranceFeedSagaData>,
    IAmStartedByMessages<FeedReceivedEvent>,
    IHandleMessages<ValidationCompletedEvent>,
    IHandleMessages<EnrichmentCompletedEvent>,
    IHandleMessages<MappingCompletedEvent>,
    IHandleMessages<EISExecutionCompletedEvent>,
    IHandleMessages<ProcessingFailedEvent>,
    IHandleTimeouts<ProcessingTimeout>
{
    private readonly ILogger<ProcessInsuranceFeedSaga> _logger;

    public ProcessInsuranceFeedSaga(ILogger<ProcessInsuranceFeedSaga> logger)
    {
        _logger = logger;
    }

    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<ProcessInsuranceFeedSagaData> mapper)
    {
        mapper.MapSaga(saga => saga.FeedProcessingLogId)
            .ToMessage<FeedReceivedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<ValidationCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<EnrichmentCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<MappingCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<EISExecutionCompletedEvent>(msg => msg.FeedProcessingLogId)
            .ToMessage<ProcessingFailedEvent>(msg => msg.FeedProcessingLogId);
    }

    public async Task Handle(FeedReceivedEvent message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Saga started for feed {FeedIdentifier}", message.FeedIdentifier);

        Data.FeedProcessingLogId = message.FeedProcessingLogId;
        Data.FeedIdentifier = message.FeedIdentifier;
        Data.FeedType = message.FeedType;
        Data.ReceivedAt = message.ReceivedAt;
        Data.CurrentStatus = "Received";

        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromSeconds(60), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Validation",
            TimeoutAt = DateTime.UtcNow.AddSeconds(60)
        });

        var validateCommand = new ValidateFeedCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            RawXmlContent = message.RawXmlContent,
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(validateCommand);
    }

    public async Task Handle(ValidationCompletedEvent message, IMessageHandlerContext context)
    {
        if (!message.IsValid)
        {
            _logger.LogWarning("Validation failed for feed {FeedIdentifier}: {Errors}",
                message.FeedIdentifier, string.Join(", ", message.ValidationErrors));

            await HandleFailure(context, "Validation", string.Join("; ", message.ValidationErrors), false);
            return;
        }

        _logger.LogInformation("Validation completed for feed {FeedIdentifier}", message.FeedIdentifier);

        Data.CurrentStatus = "Validated";
        Data.ParsedDataJson = System.Text.Json.JsonSerializer.Serialize(message.ParsedData);

        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromMinutes(3), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Enrichment",
            TimeoutAt = DateTime.UtcNow.AddMinutes(3)
        });

        var enrichCommand = new EnrichFeedCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            ParsedData = message.ParsedData,
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(enrichCommand);
    }

    public async Task Handle(EnrichmentCompletedEvent message, IMessageHandlerContext context)
    {
        if (!message.IsSuccessful)
        {
            _logger.LogWarning("Enrichment failed for feed {FeedIdentifier}", message.FeedIdentifier);
            await HandleFailure(context, "Enrichment", "Enrichment process failed", true);
            return;
        }

        _logger.LogInformation("Enrichment completed for feed {FeedIdentifier}", message.FeedIdentifier);

        Data.CurrentStatus = "Enriched";
        Data.EnrichedDataJson = message.EnrichedDataJson;
        Data.Warnings.AddRange(message.Warnings);

        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromSeconds(60), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Mapping",
            TimeoutAt = DateTime.UtcNow.AddSeconds(60)
        });

        var mapCommand = new MapFeedCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            EnrichedDataJson = message.EnrichedDataJson,
            FeedType = Data.FeedType,
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(mapCommand);
    }

    public async Task Handle(MappingCompletedEvent message, IMessageHandlerContext context)
    {
        if (!message.IsSuccessful)
        {
            _logger.LogWarning("Mapping failed for feed {FeedIdentifier}", message.FeedIdentifier);
            await HandleFailure(context, "Mapping", "Mapping process failed", false);
            return;
        }

        _logger.LogInformation("Mapping completed for feed {FeedIdentifier}", message.FeedIdentifier);

        Data.CurrentStatus = "Mapped";
        Data.MappedDataJson = message.MappedDataJson;

        await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromMinutes(5), new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Execution",
            TimeoutAt = DateTime.UtcNow.AddMinutes(5)
        });

        var executeCommand = new ExecuteEISIntegrationCommand
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            FeedIdentifier = message.FeedIdentifier,
            MappedDataJson = message.MappedDataJson,
            FeedType = message.FeedType,
            CorrelationId = message.CorrelationId
        };

        await context.SendLocal(executeCommand);
    }

    public async Task Handle(EISExecutionCompletedEvent message, IMessageHandlerContext context)
    {
        if (!message.IsSuccessful)
        {
            _logger.LogWarning("EIS execution failed for feed {FeedIdentifier}: {Error}",
                message.FeedIdentifier, message.ErrorMessage);
            await HandleFailure(context, "Execution", message.ErrorMessage ?? "Unknown error", true);
            return;
        }

        _logger.LogInformation("EIS execution completed successfully for feed {FeedIdentifier}", message.FeedIdentifier);

        Data.CurrentStatus = "Completed";
        Data.EISResponse = message.EISResponse;

        MarkAsComplete();
    }

    public async Task Handle(ProcessingFailedEvent message, IMessageHandlerContext context)
    {
        _logger.LogError("Processing failed for feed {FeedIdentifier} at step {Step}: {Reason}",
            message.FeedIdentifier, message.FailedStep, message.FailureReason);

        Data.RetryCount++;
        Data.LastRetryAt = DateTime.UtcNow;

        if (message.IsTransientError && Data.RetryCount < 3)
        {
            _logger.LogInformation("Attempting retry {RetryCount} for feed {FeedIdentifier}",
                Data.RetryCount, message.FeedIdentifier);

            await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, Data.RetryCount)));
        }
        else
        {
            _logger.LogError("Max retries exceeded or permanent error for feed {FeedIdentifier}. Marking as failed.",
                message.FeedIdentifier);

            Data.CurrentStatus = "Failed";
            MarkAsComplete();
        }
    }

    public async Task Timeout(ProcessingTimeout timeout, IMessageHandlerContext context)
    {
        _logger.LogWarning("Timeout occurred for feed {FeedIdentifier} at step {Step}",
            Data.FeedIdentifier, timeout.Step);

        await HandleFailure(context, timeout.Step, $"Timeout after waiting for {timeout.Step}", true);
    }

    private async Task HandleFailure(IMessageHandlerContext context, string step, string reason, bool isTransient)
    {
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
