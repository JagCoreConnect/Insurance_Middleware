# InsuranceEIS.Messages - Project Overview

## Purpose

**InsuranceEIS.Messages** contains all NServiceBus message contracts (commands, events, and timeouts) used for communication between components in the distributed system.

## Key Principle

Message-based architecture for:
- ✅ Loose coupling between components
- ✅ Reliable, asynchronous communication
- ✅ Saga orchestration
- ✅ Event-driven processing

## Project Structure

```
InsuranceEIS.Messages/
├── Commands/
│   ├── ValidateFeedCommand.cs
│   ├── EnrichFeedCommand.cs
│   ├── MapFeedCommand.cs
│   └── ExecuteEISIntegrationCommand.cs
├── Events/
│   ├── FeedReceivedEvent.cs
│   ├── ValidationCompletedEvent.cs
│   ├── EnrichmentCompletedEvent.cs
│   ├── MappingCompletedEvent.cs
│   ├── EISExecutionCompletedEvent.cs
│   └── ProcessingFailedEvent.cs
└── Timeouts/
    └── ProcessingTimeout.cs
```

---

## Message Types

### 1. **Commands** (`/Commands`)

Commands represent **instructions to do something**. They are sent to a specific endpoint.

#### ValidateFeedCommand
Instructs the system to validate an XML feed.

```csharp
public class ValidateFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public string RawXmlContent { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Sent by**: ProcessInsuranceFeedSaga
**Handled by**: GenericValidateFeedHandler
**Purpose**: Parse and validate XML feed

#### EnrichFeedCommand
Instructs the system to enrich feed data from parent company SDK.

```csharp
public class EnrichFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public Dictionary<string, object> ParsedData { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Sent by**: ProcessInsuranceFeedSaga
**Handled by**: GenericEnrichFeedHandler
**Purpose**: Call parent SDK APIs to get additional data

#### MapFeedCommand
Instructs the system to map enriched data to EIS format.

```csharp
public class MapFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public string EnrichedDataJson { get; set; }
    public int FeedType { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Sent by**: ProcessInsuranceFeedSaga
**Handled by**: GenericMapFeedHandler
**Purpose**: Transform data using database-driven mappings

#### ExecuteEISIntegrationCommand
Instructs the system to execute EIS API call.

```csharp
public class ExecuteEISIntegrationCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public string MappedDataJson { get; set; }
    public int FeedType { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Sent by**: ProcessInsuranceFeedSaga
**Handled by**: GenericExecuteEISIntegrationHandler
**Purpose**: Submit mapped data to EIS system

---

### 2. **Events** (`/Events`)

Events represent **something that has happened**. They are published to all interested subscribers.

#### FeedReceivedEvent
Published when a new feed is received via API.

```csharp
public class FeedReceivedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public int FeedType { get; set; }
    public string RawXmlContent { get; set; }
    public DateTime ReceivedAt { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Published by**: FeedController
**Subscribers**: ProcessInsuranceFeedSaga (starts the saga)
**Purpose**: Initiate feed processing workflow

#### ValidationCompletedEvent
Published when validation step completes.

```csharp
public class ValidationCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; }
    public Dictionary<string, object> ParsedData { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Published by**: GenericValidateFeedHandler
**Subscribers**: ProcessInsuranceFeedSaga
**Purpose**: Signal validation result to saga

#### EnrichmentCompletedEvent
Published when enrichment step completes.

```csharp
public class EnrichmentCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public bool IsSuccessful { get; set; }
    public string EnrichedDataJson { get; set; }
    public List<string> Warnings { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Published by**: GenericEnrichFeedHandler
**Subscribers**: ProcessInsuranceFeedSaga
**Purpose**: Signal enrichment result to saga

#### MappingCompletedEvent
Published when mapping step completes.

```csharp
public class MappingCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public bool IsSuccessful { get; set; }
    public string MappedDataJson { get; set; }
    public int FeedType { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Published by**: GenericMapFeedHandler
**Subscribers**: ProcessInsuranceFeedSaga
**Purpose**: Signal mapping result to saga

#### EISExecutionCompletedEvent
Published when EIS execution completes.

```csharp
public class EISExecutionCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public bool IsSuccessful { get; set; }
    public string? EISResponse { get; set; }
    public string? ErrorMessage { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Published by**: GenericExecuteEISIntegrationHandler
**Subscribers**: ProcessInsuranceFeedSaga
**Purpose**: Signal EIS execution result to saga

#### ProcessingFailedEvent
Published when any processing step fails.

```csharp
public class ProcessingFailedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; }
    public string FailureReason { get; set; }
    public string FailedStep { get; set; }
    public bool IsTransientError { get; set; }
    public int RetryCount { get; set; }
    public Guid CorrelationId { get; set; }
}
```

**Published by**: Various handlers or saga
**Subscribers**: ProcessInsuranceFeedSaga, monitoring systems
**Purpose**: Signal failure and trigger retry/compensation logic

---

### 3. **Timeouts** (`/Timeouts`)

Timeouts are special messages that are delivered after a specified delay.

#### ProcessingTimeout
Used by saga to implement timeouts for each processing step.

```csharp
public class ProcessingTimeout
{
    public Guid FeedProcessingLogId { get; set; }
    public string Step { get; set; }
    public DateTime TimeoutAt { get; set; }
}
```

**Sent by**: ProcessInsuranceFeedSaga
**Handled by**: ProcessInsuranceFeedSaga (via IHandleTimeouts<ProcessingTimeout>)
**Purpose**: Detect hung processing steps and trigger compensation

**Usage Example:**
```csharp
await RequestTimeout<ProcessingTimeout>(context, TimeSpan.FromSeconds(60), new ProcessingTimeout
{
    FeedProcessingLogId = message.FeedProcessingLogId,
    Step = "Validation",
    TimeoutAt = DateTime.UtcNow.AddSeconds(60)
});
```

---

## Message Flow

### Complete Message Sequence

```
1. API receives feed
   ↓
   Publish: FeedReceivedEvent
   ↓
2. Saga starts, sends: ValidateFeedCommand
   ↓
   Handler publishes: ValidationCompletedEvent
   ↓
3. Saga sends: EnrichFeedCommand
   ↓
   Handler publishes: EnrichmentCompletedEvent
   ↓
4. Saga sends: MapFeedCommand
   ↓
   Handler publishes: MappingCompletedEvent
   ↓
5. Saga sends: ExecuteEISIntegrationCommand
   ↓
   Handler publishes: EISExecutionCompletedEvent
   ↓
6. Saga marks complete

ERROR at any step:
   ↓
   Publish: ProcessingFailedEvent
   ↓
   Saga evaluates retry or compensate
```

---

## Design Patterns

### Command Pattern
- Commands are **imperative** ("ValidateFeed", "EnrichFeed")
- Sent to a specific handler
- Only one handler per command
- Represent **intent to change state**

### Event Pattern
- Events are **past tense** ("ValidationCompleted", "EnrichmentCompleted")
- Published to all interested parties
- Multiple subscribers possible
- Represent **state changes that occurred**

### Correlation
All messages include `CorrelationId` for:
- Distributed tracing
- Log aggregation
- End-to-end visibility

---

## Message Versioning

### Adding New Properties

Safe to add:
```csharp
public class ValidateFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    // Existing properties...

    public string? NewOptionalProperty { get; set; }  // ✅ Safe - optional
}
```

Requires migration:
```csharp
public class ValidateFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string RequiredNewProperty { get; set; }  // ❌ Breaking change
}
```

### Message Evolution Strategy
1. Add new properties as **optional** (nullable)
2. Keep old properties for backward compatibility
3. Use message mappers for transformation
4. Version endpoints if breaking changes needed

---

## Best Practices

### 1. **Immutable Messages**
Messages should be immutable (no setters after construction in production code).

```csharp
public class ValidateFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; init; }  // init-only property
    public string FeedIdentifier { get; init; }
}
```

### 2. **Correlation**
Always include correlation ID for tracing.

```csharp
public class SomeCommand : ICommand
{
    public Guid CorrelationId { get; set; } = Guid.NewGuid();
}
```

### 3. **Message Size**
Keep messages small:
- ✅ Include IDs and references
- ✅ Store large data in database
- ❌ Don't include large XML/JSON in messages (store ID instead)

Exception: `RawXmlContent` is included for processing convenience but could be optimized.

### 4. **Naming Conventions**
- Commands: `<Verb><Noun>Command` (e.g., ValidateFeedCommand)
- Events: `<Noun><PastTenseVerb>Event` (e.g., ValidationCompletedEvent)
- Timeouts: `<Context>Timeout` (e.g., ProcessingTimeout)

---

## Testing Messages

Messages are POCOs and easy to test:

```csharp
[Fact]
public void ValidateFeedCommand_HasRequiredProperties()
{
    // Arrange
    var command = new ValidateFeedCommand
    {
        FeedProcessingLogId = Guid.NewGuid(),
        FeedIdentifier = "TEST-001",
        RawXmlContent = "<test/>",
        CorrelationId = Guid.NewGuid()
    };

    // Assert
    command.FeedProcessingLogId.Should().NotBeEmpty();
    command.FeedIdentifier.Should().Be("TEST-001");
}
```

---

## Dependencies

- **NServiceBus** (9.0) - Message infrastructure

---

## Used By

- **InsuranceEIS.Saga** - Sends commands, handles events
- **InsuranceEIS.API** - Publishes FeedReceivedEvent
- **All handlers** - Process commands, publish events

---

## Message Serialization

NServiceBus handles serialization automatically:
- Default: JSON
- Supports: XML, binary
- Cross-platform compatible

---

## Retry Policies

NServiceBus provides automatic retry for failed message processing:

```csharp
// Configured in Program.cs
var recoverability = endpointConfiguration.Recoverability();
recoverability.Delayed(delayed =>
{
    delayed.NumberOfRetries(3);
    delayed.TimeIncrease(TimeSpan.FromSeconds(10));
});
```

Failed messages go to:
1. Immediate retries (5 times)
2. Delayed retries (3 times, 10s increment)
3. Error queue (dead letter)

---

## Monitoring

Monitor message processing via:
- ServiceControl (NServiceBus monitoring tool)
- Application Insights
- Custom logging in handlers

---

**Project Type**: Class Library (.NET 8)
**Dependencies**: NServiceBus (9.0)
**Target Framework**: net8.0
