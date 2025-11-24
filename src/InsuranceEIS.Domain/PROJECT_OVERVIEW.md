# InsuranceEIS.Domain - Project Overview

## Purpose

**InsuranceEIS.Domain** is the core domain layer containing all business entities, enums, domain models, and repository interfaces. This project has **NO external dependencies** and represents the pure business domain of the insurance integration system.

## Key Principle

This project follows **Domain-Driven Design (DDD)** principles:
- ✅ No dependencies on other projects
- ✅ No framework dependencies
- ✅ Pure business logic and entities
- ✅ All other projects depend on this one

## Project Structure

```
InsuranceEIS.Domain/
├── Common/
│   └── BaseEntity.cs              # Base class for all entities
├── Entities/
│   ├── FeedProcessingLog.cs       # Feed processing tracking
│   ├── ProcessingAudit.cs         # Audit trail for each step
│   ├── MappingConfiguration.cs    # Field mapping rules
│   ├── EnrichmentCache.cs         # Cached enrichment data
│   └── IntegrationErrorLog.cs     # Error logging
├── Enums/
│   ├── FeedType.cs                # Types of insurance feeds
│   ├── ProcessingStatus.cs        # Feed processing states
│   └── ErrorClassification.cs     # Error categorization
├── Models/
│   ├── PolicyDetails.cs           # Policy domain model
│   ├── CustomerInfo.cs            # Customer domain model
│   ├── CoverageData.cs            # Coverage domain model
│   └── EnrichedFeedData.cs        # Enriched feed container
└── Interfaces/
    ├── IRepository.cs             # Generic repository interface
    ├── IFeedProcessingLogRepository.cs
    ├── IMappingConfigurationRepository.cs
    └── IEnrichmentCacheRepository.cs
```

---

## Core Components

### 1. **Entities** (`/Entities`)

#### FeedProcessingLog
Tracks the complete lifecycle of a feed from reception to completion.

**Properties:**
- `FeedIdentifier` - Unique identifier for the feed
- `FeedType` - Type of feed (Policy, Billing, Claims, etc.)
- `Status` - Current processing status
- `ReceivedAt`, `CompletedAt` - Timestamps
- `RawXmlContent` - Original XML
- `EnrichedData`, `MappedData`, `EISResponse` - Processing outputs
- `RetryCount` - Number of retry attempts
- `SagaId` - Correlation to NServiceBus saga

**Usage:**
```csharp
var feedLog = new FeedProcessingLog
{
    FeedIdentifier = "FEED-001",
    FeedType = FeedType.Policy,
    Status = ProcessingStatus.Received,
    ReceivedAt = DateTime.UtcNow,
    RawXmlContent = xmlContent
};
```

#### ProcessingAudit
Provides detailed audit trail for each processing step.

**Properties:**
- `FeedProcessingLogId` - Foreign key to parent feed
- `Step` - Processing step name (Validation, Enrichment, etc.)
- `Input`, `Output` - Step inputs and outputs
- `DurationMs` - Execution time
- `IsSuccess` - Success/failure flag
- `ErrorMessage` - Error details if failed

#### MappingConfiguration
Database-driven field mapping rules.

**Properties:**
- `FeedType` - Applicable feed type
- `SourceField` - Source field path (e.g., "PolicyDetails.PolicyNumber")
- `TargetField` - Target field name for EIS
- `TransformRule` - Transformation to apply (uppercase, dateformat, etc.)
- `IsRequired` - Required field flag
- `DefaultValue` - Default if missing
- `Order` - Processing order

**Example:**
```csharp
new MappingConfiguration
{
    FeedType = FeedType.Policy,
    SourceField = "PolicyDetails.PolicyNumber",
    TargetField = "policyNumber",
    IsRequired = true,
    Order = 1
}
```

#### EnrichmentCache
Caches data from parent company SDK to reduce API calls.

**Properties:**
- `Key` - Cache key (e.g., "policy_POL-12345")
- `Value` - Serialized cached data
- `ExpiresAt` - Cache expiration timestamp
- `Source` - Data source identifier

#### IntegrationErrorLog
Logs all integration errors for analysis and troubleshooting.

**Properties:**
- `Service` - Service that errored (ParentSDK, EIS, etc.)
- `ErrorMessage`, `StackTrace` - Error details
- `Classification` - Transient, Permanent, etc.
- `RetryCount` - Attempts made
- `CorrelationId` - Trace across systems

---

### 2. **Enums** (`/Enums`)

#### FeedType
```csharp
public enum FeedType
{
    Unknown = 0,
    Policy = 1,         // Policy creation/update
    Billing = 2,        // Billing transactions
    Claims = 3,         // Claims processing
    Payment = 4,        // Payment processing
    Endorsement = 5,    // Policy endorsements
    Cancellation = 6,   // Policy cancellations
    Renewal = 7         // Policy renewals
    // Extensible - add new types here
}
```

#### ProcessingStatus
```csharp
public enum ProcessingStatus
{
    Received = 0,       // Feed received
    Validated = 1,      // Validation complete
    Enriched = 2,       // Enrichment complete
    Mapped = 3,         // Mapping complete
    Executed = 4,       // EIS execution complete
    Completed = 5,      // Fully processed
    Failed = 6,         // Processing failed
    Compensating = 7,   // Compensation in progress
    Compensated = 8     // Compensation complete
}
```

#### ErrorClassification
```csharp
public enum ErrorClassification
{
    Unknown = 0,
    Transient = 1,      // Temporary (network, timeout) - Retry
    Permanent = 2,      // Business logic error - Don't retry
    Configuration = 3,  // Configuration issue
    Validation = 4,     // Validation failure
    Business = 5,       // Business rule violation
    External = 6        // External system error
}
```

---

### 3. **Models** (`/Models`)

Domain models represent rich business objects with behavior.

#### PolicyDetails
```csharp
public class PolicyDetails
{
    public string PolicyNumber { get; set; }
    public string PolicyHolderName { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public decimal Premium { get; set; }
    public string Status { get; set; }
    public List<Coverage> Coverages { get; set; }
    public Dictionary<string, object> AdditionalData { get; set; }
}
```

#### CustomerInfo
```csharp
public class CustomerInfo
{
    public string CustomerId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public string Email { get; set; }
    public Address Address { get; set; }
    public Dictionary<string, object> AdditionalData { get; set; }
}
```

#### EnrichedFeedData
Container for all enriched data from multiple sources.

```csharp
public class EnrichedFeedData
{
    public string FeedIdentifier { get; set; }
    public Dictionary<string, object> OriginalData { get; set; }  // From XML
    public PolicyDetails? PolicyDetails { get; set; }              // From SDK
    public CustomerInfo? CustomerInfo { get; set; }                // From SDK
    public List<CoverageData> CoverageData { get; set; }          // From SDK
    public Dictionary<string, object> AdditionalEnrichments { get; set; }
    public DateTime EnrichedAt { get; set; }
}
```

---

### 4. **Interfaces** (`/Interfaces`)

#### IRepository<T>
Generic repository interface for data access.

```csharp
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate, ...);
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(T entity, CancellationToken cancellationToken = default);
    Task DeleteAsync(T entity, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

#### IFeedProcessingLogRepository
Specialized repository for feed processing logs.

```csharp
public interface IFeedProcessingLogRepository : IRepository<FeedProcessingLog>
{
    Task<FeedProcessingLog?> GetByFeedIdentifierAsync(string feedIdentifier, ...);
    Task<IEnumerable<FeedProcessingLog>> GetByStatusAsync(ProcessingStatus status, ...);
    Task<IEnumerable<FeedProcessingLog>> GetFailedFeedsAsync(int maxRetries, ...);
}
```

---

### 5. **Common** (`/Common`)

#### BaseEntity
Base class for all entities with common properties.

```csharp
public abstract class BaseEntity
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }

    protected BaseEntity()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
    }
}
```

All entities inherit from `BaseEntity` for consistency.

---

## Design Principles

### 1. **No External Dependencies**
- Only system libraries (System.*, no NuGet packages)
- Can be used in any context
- Pure C# domain logic

### 2. **Rich Domain Models**
- Models contain both data and behavior
- Business rules encapsulated in models
- Not anemic data transfer objects

### 3. **Separation of Concerns**
- Entities: Database-mapped objects
- Models: Business domain objects
- Enums: Type-safe constants
- Interfaces: Contracts for implementations

### 4. **Extensibility**
- Add new FeedType values easily
- Add new entities as needed
- Extend models with AdditionalData dictionaries

---

## Usage Examples

### Creating a Feed Log
```csharp
var feedLog = new FeedProcessingLog
{
    FeedIdentifier = "POLICY-2025-001",
    FeedType = FeedType.Policy,
    Status = ProcessingStatus.Received,
    ReceivedAt = DateTime.UtcNow,
    RawXmlContent = xmlContent
};

await _repository.AddAsync(feedLog);
await _repository.SaveChangesAsync();
```

### Auditing a Processing Step
```csharp
var audit = new ProcessingAudit
{
    FeedProcessingLogId = feedLog.Id,
    SagaId = sagaId,
    Step = "Validation",
    Input = inputJson,
    Output = outputJson,
    Timestamp = DateTime.UtcNow,
    DurationMs = 150,
    IsSuccess = true
};

feedLog.ProcessingAudits.Add(audit);
```

### Enriching Feed Data
```csharp
var enrichedData = new EnrichedFeedData
{
    FeedIdentifier = "POLICY-2025-001",
    OriginalData = parsedXmlData,
    PolicyDetails = await _parentSdk.GetPolicyDetailsAsync(policyNumber),
    CustomerInfo = await _parentSdk.GetCustomerInfoAsync(customerId),
    EnrichedAt = DateTime.UtcNow
};
```

---

## Testing

Domain entities and models are easily testable:

```csharp
[Fact]
public void FeedProcessingLog_Constructor_SetsDefaults()
{
    // Arrange & Act
    var feedLog = new FeedProcessingLog();

    // Assert
    feedLog.Id.Should().NotBeEmpty();
    feedLog.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    feedLog.RetryCount.Should().Be(0);
}
```

---

## Dependencies

**None** - This is a pure domain layer.

---

## Used By

All other projects in the solution:
- `InsuranceEIS.Application` - Business logic
- `InsuranceEIS.Persistence` - Data access
- `InsuranceEIS.Infrastructure` - External integrations
- `InsuranceEIS.Saga` - Orchestration
- `InsuranceEIS.API` - Web API

---

## Extensibility

### Adding a New Entity
1. Create class inheriting from `BaseEntity`
2. Add properties
3. Create corresponding repository interface
4. Implement repository in Persistence layer

### Adding a New Feed Type
1. Add enum value to `FeedType`
2. Update required field validation
3. Add mapping configurations
4. Create feed-specific processor (optional)

---

## Best Practices

1. ✅ Keep domain logic pure and framework-agnostic
2. ✅ Use value objects for complex types (Address, Money, etc.)
3. ✅ Validate invariants in entity constructors
4. ✅ Use enums for type safety
5. ✅ Document business rules in XML comments
6. ✅ Keep entities focused (Single Responsibility)

---

**Project Type**: Class Library (.NET 8)
**Dependencies**: None
**NuGet Packages**: None
**Target Framework**: net8.0
