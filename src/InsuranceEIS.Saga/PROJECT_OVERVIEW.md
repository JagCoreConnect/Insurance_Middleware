# InsuranceEIS.Saga - Project Overview

## Purpose

**InsuranceEIS.Saga** implements NServiceBus saga pattern for orchestrating long-running feed processing workflows.

## Responsibilities

- ✅ Saga orchestration (ProcessInsuranceFeedSaga)
- ✅ Message handlers (validate, enrich, map, execute)
- ✅ State management across distributed steps
- ✅ Timeout handling
- ✅ Compensation logic

## Project Structure

```
InsuranceEIS.Saga/
├── ProcessInsuranceFeedSaga.cs         # Main orchestrator
├── ProcessInsuranceFeedSagaData.cs     # Saga state
└── Handlers/
    ├── ValidateFeedHandler.cs (original)
    ├── EnrichFeedHandler.cs (original)
    ├── MapFeedHandler.cs (original)
    ├── ExecuteEISIntegrationHandler.cs (original)
    └── GenericHandlers.cs (NEW - uses ProcessorFactory)
```

## Core Components

### ProcessInsuranceFeedSaga

**Generic orchestrator** using NServiceBus saga pattern:

```csharp
public class ProcessInsuranceFeedSaga : Saga<ProcessInsuranceFeedSagaData>,
    IAmStartedByMessages<FeedReceivedEvent>,           // Starts saga
    IHandleMessages<ValidationCompletedEvent>,          // Validation result
    IHandleMessages<EnrichmentCompletedEvent>,          // Enrichment result
    IHandleMessages<MappingCompletedEvent>,             // Mapping result
    IHandleMessages<EISExecutionCompletedEvent>,        // Execution result
    IHandleMessages<ProcessingFailedEvent>,             // Failure handling
    IHandleTimeouts<ProcessingTimeout>                  // Timeout handling
```

**Correlation:**
```csharp
protected override void ConfigureHowToFindSaga(SagaPropertyMapper<ProcessInsuranceFeedSagaData> mapper)
{
    mapper.MapSaga(saga => saga.FeedProcessingLogId)
        .ToMessage<FeedReceivedEvent>(msg => msg.FeedProcessingLogId)
        .ToMessage<ValidationCompletedEvent>(msg => msg.FeedProcessingLogId);
    // ... other message types
}
```

### ProcessInsuranceFeedSagaData

Saga state persisted between steps:

```csharp
public class ProcessInsuranceFeedSagaData : ContainSagaData
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public int FeedType { get; set; }
    public string CurrentStatus { get; set; }
    public string? ParsedDataJson { get; set; }
    public string? EnrichedDataJson { get; set; }
    public string? MappedDataJson { get; set; }
    public int RetryCount { get; set; }
}
```

## Message Flow

```
FeedReceivedEvent
  ↓
Saga: Send ValidateFeedCommand, Set timeout (60s)
  ↓
ValidationCompletedEvent
  ↓ (if valid)
Saga: Send EnrichFeedCommand, Set timeout (180s)
  ↓
EnrichmentCompletedEvent
  ↓ (if successful)
Saga: Send MapFeedCommand, Set timeout (60s)
  ↓
MappingCompletedEvent
  ↓ (if successful)
Saga: Send ExecuteEISIntegrationCommand, Set timeout (300s)
  ↓
EISExecutionCompletedEvent
  ↓ (if successful)
Saga: MarkAsComplete()
```

## Generic Handlers (NEW!)

### GenericValidateFeedHandler

Uses **ProcessorFactory** to select appropriate processor:

```csharp
public class GenericValidateFeedHandler : IHandleMessages<ValidateFeedCommand>
{
    private readonly IProcessorFactory _processorFactory;

    public async Task Handle(ValidateFeedCommand message, IMessageHandlerContext context)
    {
        var feed = await _feedRepository.GetByIdAsync(message.FeedProcessingLogId);

        // Factory selects processor based on feed type!
        var processor = _processorFactory.GetValidationProcessor(feed.FeedType);

        var result = await processor.ProcessAsync(message.RawXmlContent, feed.FeedType);

        // Publish event
        await context.Publish(new ValidationCompletedEvent { ... });
    }
}
```

**Same pattern for:**
- `GenericEnrichFeedHandler`
- `GenericMapFeedHandler`
- `GenericExecuteEISIntegrationHandler`

## Timeout Handling

```csharp
public async Task Handle(FeedReceivedEvent message, IMessageHandlerContext context)
{
    // Set timeout for this step
    await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromSeconds(60),
        new ProcessingTimeout
        {
            FeedProcessingLogId = message.FeedProcessingLogId,
            Step = "Validation",
            TimeoutAt = DateTime.UtcNow.AddSeconds(60)
        });

    // Send command
    await context.SendLocal(new ValidateFeedCommand { ... });
}

public async Task Timeout(ProcessingTimeout timeout, IMessageHandlerContext context)
{
    _logger.LogWarning("Timeout at step {Step}", timeout.Step);

    // Handle timeout - retry or fail
    await HandleFailure(context, timeout.Step, "Timeout", isTransient: true);
}
```

## Error Handling & Retry

```csharp
public async Task Handle(ProcessingFailedEvent message, IMessageHandlerContext context)
{
    Data.RetryCount++;

    if (message.IsTransientError && Data.RetryCount < 3)
    {
        // Exponential backoff
        await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, Data.RetryCount)));

        // Retry the failed step
        // ... retry logic
    }
    else
    {
        // Max retries or permanent error
        Data.CurrentStatus = "Failed";
        MarkAsComplete();
    }
}
```

## Compensation Logic

If a step fails after others succeeded:

```csharp
private async Task CompensateAsync(IMessageHandlerContext context)
{
    Data.CurrentStatus = "Compensating";

    // Reverse previous operations if needed
    // E.g., delete partially created records in EIS

    Data.CurrentStatus = "Compensated";
    MarkAsComplete();
}
```

## Testing

### Saga Testing with NServiceBus.Testing

```csharp
[Fact]
public async Task Handle_FeedReceivedEvent_StartsValidation()
{
    // Arrange
    var saga = new ProcessInsuranceFeedSaga(_logger);
    var context = new TestableMessageHandlerContext();

    var feedReceivedEvent = new FeedReceivedEvent
    {
        FeedProcessingLogId = Guid.NewGuid(),
        FeedIdentifier = "TEST-001"
    };

    // Act
    await saga.Handle(feedReceivedEvent, context);

    // Assert
    saga.Data.FeedIdentifier.Should().Be("TEST-001");
    context.SentMessages.Should().HaveCount(1);
    context.SentMessages[0].Message.Should().BeOfType<ValidateFeedCommand>();
}
```

## Dependencies

- **InsuranceEIS.Domain** - Entities
- **InsuranceEIS.Messages** - Commands/Events
- **InsuranceEIS.Application** - Processors
- **NServiceBus** (9.0) - Saga framework
- **NServiceBus.Persistence.Sql** - State storage

---

**Target Framework**: net8.0
