# InsuranceEIS.Application - Project Overview

## Purpose

**InsuranceEIS.Application** contains business logic, service interfaces, processors, and factories. This is the **orchestration layer** that coordinates domain entities with infrastructure services.

## Key Responsibilities

- ✅ XML parsing and validation
- ✅ Data enrichment orchestration
- ✅ Field mapping logic
- ✅ Generic processor architecture (Strategy Pattern)
- ✅ Processor factory (Factory Pattern)
- ✅ Business rule validation

## Project Structure

```
InsuranceEIS.Application/
├── Factories/
│   └── ProcessorFactory.cs           # Creates appropriate processor by feed type
├── Interfaces/
│   ├── Factories/
│   │   └── IProcessorFactory.cs
│   ├── Pipeline/
│   │   ├── IPipelineStep.cs          # Generic pipeline step interface
│   │   └── IProcessingPipeline.cs    # Pipeline orchestration
│   ├── Processors/
│   │   └── IFeedProcessor.cs         # Base processor + specialized interfaces
│   ├── IXmlParserService.cs
│   ├── IDataEnrichmentService.cs
│   ├── IMappingService.cs
│   ├── IParentCompanyService.cs
│   └── IEISIntegrationService.cs
├── Processors/
│   ├── ValidationProcessors.cs        # Policy, Billing, Claims validators
│   ├── EnrichmentProcessors.cs        # Generic enrichment
│   ├── MappingProcessors.cs           # Generic mapping
│   └── ExecutionProcessors.cs         # Generic EIS execution
├── Services/
│   ├── XmlParserService.cs
│   ├── DataEnrichmentService.cs
│   └── MappingService.cs
└── Validators/
    └── FeedDataValidator.cs           # FluentValidation validators
```

---

## Core Components

### 1. **Processor Architecture** (NEW!)

#### IFeedProcessor<TInput, TOutput>
Base interface for all processors using **Strategy Pattern**.

```csharp
public interface IFeedProcessor<TInput, TOutput>
{
    Task<ProcessorResult<TOutput>> ProcessAsync(TInput input, FeedType feedType, ...);
    bool SupportsType(FeedType feedType);  // Strategy selection
}
```

**Specialized Interfaces:**
```csharp
public interface IValidationProcessor : IFeedProcessor<string, Dictionary<string, object>> {}
public interface IEnrichmentProcessor : IFeedProcessor<Dictionary<string, object>, EnrichedFeedData> {}
public interface IMappingProcessor : IFeedProcessor<EnrichedFeedData, object> {}
public interface IExecutionProcessor : IFeedProcessor<object, string> {}
```

**Benefits:**
- Feed-type-specific processing
- Easy to add new feed types
- Clean separation of concerns
- Testable with mocks

#### ProcessorFactory
**Factory Pattern** implementation that selects appropriate processor.

```csharp
public class ProcessorFactory : IProcessorFactory
{
    public IValidationProcessor GetValidationProcessor(FeedType feedType)
    {
        // Gets all registered processors from DI
        var processors = _serviceProvider.GetServices<IValidationProcessor>();

        // Returns first processor where SupportsType(feedType) == true
        return processors.First(p => p.SupportsType(feedType));
    }
}
```

**Usage:**
```csharp
var processor = _processorFactory.GetValidationProcessor(FeedType.Policy);
var result = await processor.ProcessAsync(xmlContent, FeedType.Policy);
```

---

### 2. **Validation Processors**

#### PolicyValidationProcessor
Validates policy feed XML.

```csharp
public class PolicyValidationProcessor : IValidationProcessor
{
    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(
        string input, FeedType feedType, CancellationToken cancellationToken)
    {
        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(
            input, feedType, cancellationToken);

        return new ProcessorResult<Dictionary<string, object>>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Policy;
}
```

**Also Available:**
- `BillingValidationProcessor`
- `ClaimsValidationProcessor`
- Add more as needed!

---

### 3. **Services**

#### XmlParserService
Core XML parsing and validation service.

**Methods:**
```csharp
// Parse and validate XML
Task<(bool IsValid, Dictionary<string, object> ParsedData, List<string> Errors)>
    ParseAndValidateAsync(string xmlContent, FeedType feedType, ...);

// Identify feed type from XML structure
FeedType IdentifyFeedType(string xmlContent);
```

**Usage:**
```csharp
var feedType = _xmlParser.IdentifyFeedType(xmlContent);
// Returns: FeedType.Policy (if root element contains "policy")

var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(
    xmlContent,
    FeedType.Policy,
    cancellationToken
);

if (isValid)
{
    // parsedData contains: {"PolicyNumber": "POL-123", "EffectiveDate": "2025-01-01", ...}
}
```

**Feed Type Identification:**
```csharp
public FeedType IdentifyFeedType(string xmlContent)
{
    var doc = XDocument.Parse(xmlContent);
    var rootName = doc.Root?.Name.LocalName.ToLowerInvariant();

    return rootName switch
    {
        var name when name?.Contains("policy") => FeedType.Policy,
        var name when name?.Contains("billing") => FeedType.Billing,
        var name when name?.Contains("claim") => FeedType.Claims,
        // ... extensible
    };
}
```

#### DataEnrichmentService
Orchestrates data enrichment from parent company SDK.

**Methods:**
```csharp
Task<EnrichedFeedData> EnrichAsync(string feedIdentifier, Dictionary<string, object> parsedData, ...);
Task<bool> ValidateEnrichedDataAsync(EnrichedFeedData enrichedData, ...);
```

**Enrichment Process:**
```csharp
public async Task<EnrichedFeedData> EnrichAsync(...)
{
    var enrichedData = new EnrichedFeedData
    {
        FeedIdentifier = feedIdentifier,
        OriginalData = parsedData
    };

    var enrichmentTasks = new List<Task>();

    // Parallel enrichment for performance
    if (TryGetValue(parsedData, "PolicyNumber", out var policyNumber))
        enrichmentTasks.Add(EnrichPolicyDataAsync(enrichedData, policyNumber));

    if (TryGetValue(parsedData, "CustomerId", out var customerId))
        enrichmentTasks.Add(EnrichCustomerDataAsync(enrichedData, customerId));

    await Task.WhenAll(enrichmentTasks);  // Parallel execution!

    return enrichedData;
}
```

#### MappingService
Database-driven field mapping service.

**Methods:**
```csharp
Task<object> MapToEISFormatAsync(EnrichedFeedData enrichedData, FeedType feedType, ...);
Task LoadMappingConfigurationsAsync(FeedType feedType, ...);
```

**Mapping Process:**
```csharp
// 1. Load mappings from database
await LoadMappingConfigurationsAsync(FeedType.Policy);

// 2. Apply mappings in order
foreach (var mapping in mappings.OrderBy(m => m.Order))
{
    var value = ExtractValue(enrichedData, mapping.SourceField);

    // Apply transformation if specified
    if (!string.IsNullOrEmpty(mapping.TransformRule))
        value = ApplyTransform(value, mapping.TransformRule);

    mappedData[mapping.TargetField] = value;
}
```

**Supported Transformations:**
- `uppercase` - Convert to uppercase
- `lowercase` - Convert to lowercase
- `trim` - Trim whitespace
- `dateformat` - Format date as yyyy-MM-dd

---

### 4. **Generic Processors**

#### GenericEnrichmentProcessor
Works for **all feed types**.

```csharp
public class GenericEnrichmentProcessor : IEnrichmentProcessor
{
    public async Task<ProcessorResult<EnrichedFeedData>> ProcessAsync(
        Dictionary<string, object> input,
        FeedType feedType,
        CancellationToken cancellationToken)
    {
        var feedIdentifier = input["FeedIdentifier"]?.ToString() ?? Guid.NewGuid().ToString();
        var enrichedData = await _enrichmentService.EnrichAsync(feedIdentifier, input);

        return new ProcessorResult<EnrichedFeedData>
        {
            IsSuccess = true,
            Data = enrichedData
        };
    }

    public bool SupportsType(FeedType feedType) => true;  // All types!
}
```

**Also Generic:**
- `GenericMappingProcessor` - Maps all feed types
- `GenericExecutionProcessor` - Executes all feed types

---

## Extensibility

### Adding a New Feed Type

**Step 1:** Create validator
```csharp
public class UnderwritingValidationProcessor : IValidationProcessor
{
    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(...)
    {
        // Custom validation for underwriting feeds
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Underwriting;
}
```

**Step 2:** Register in DI
```csharp
builder.Services.AddScoped<IValidationProcessor, UnderwritingValidationProcessor>();
```

**Done!** The factory automatically uses it.

### Adding Custom Enrichment

```csharp
public class UnderwritingEnrichmentProcessor : IEnrichmentProcessor
{
    public async Task<ProcessorResult<EnrichedFeedData>> ProcessAsync(...)
    {
        // Call custom underwriting APIs
        var uwData = await _underwritingService.GetDataAsync(...);

        enrichedData.AdditionalEnrichments["UnderwritingData"] = uwData;
        return result;
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Underwriting;
}
```

---

## Design Patterns Used

| Pattern | Implementation | Purpose |
|---------|----------------|---------|
| **Strategy** | `IFeedProcessor.SupportsType()` | Select processor by feed type |
| **Factory** | `ProcessorFactory` | Create appropriate processor |
| **Repository** | Service interfaces | Abstract data access |
| **Dependency Injection** | All services | Loose coupling, testability |

---

## Error Handling

### ProcessorResult<T>
Standardized result type:

```csharp
public class ProcessorResult<T>
{
    public bool IsSuccess { get; set; }
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public Dictionary<string, object> Metadata { get; set; } = new();
}
```

**Usage:**
```csharp
var result = await processor.ProcessAsync(...);

if (result.IsSuccess)
{
    // Use result.Data
}
else
{
    // Log result.Errors
    foreach (var error in result.Errors)
        _logger.LogError(error);
}
```

---

## Testing

### Unit Testing Processors

```csharp
[Fact]
public async Task PolicyValidationProcessor_ValidXml_ReturnsSuccess()
{
    // Arrange
    var xmlParserMock = new Mock<IXmlParserService>();
    xmlParserMock
        .Setup(x => x.ParseAndValidateAsync(It.IsAny<string>(), FeedType.Policy, default))
        .ReturnsAsync((true, new Dictionary<string, object> { ["PolicyNumber"] = "POL-123" }, new List<string>()));

    var processor = new PolicyValidationProcessor(xmlParserMock.Object, _logger);

    // Act
    var result = await processor.ProcessAsync("<test/>", FeedType.Policy);

    // Assert
    result.IsSuccess.Should().BeTrue();
    result.Data.Should().ContainKey("PolicyNumber");
}
```

### Testing Factory

```csharp
[Fact]
public void ProcessorFactory_PolicyFeedType_ReturnsPolicy Validator()
{
    // Arrange
    var services = new ServiceCollection();
    services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();
    services.AddScoped<IValidationProcessor, BillingValidationProcessor>();
    var serviceProvider = services.BuildServiceProvider();

    var factory = new ProcessorFactory(serviceProvider, _logger);

    // Act
    var processor = factory.GetValidationProcessor(FeedType.Policy);

    // Assert
    processor.Should().BeOfType<PolicyValidationProcessor>();
}
```

---

## Dependencies

- **InsuranceEIS.Domain** - Entities, models, interfaces
- **FluentValidation** - Input validation
- **MediatR** - CQRS pattern (optional)
- **Microsoft.Extensions.Logging** - Logging

---

## Used By

- **InsuranceEIS.Saga** - Uses processors via factory
- **InsuranceEIS.API** - DI registration

---

## Performance Considerations

### Parallel Enrichment
```csharp
// Multiple SDK calls in parallel
var enrichmentTasks = new List<Task>
{
    EnrichPolicyDataAsync(...),
    EnrichCustomerDataAsync(...),
    EnrichCoverageDataAsync(...)
};

await Task.WhenAll(enrichmentTasks);  // Parallel execution
```

### Caching
Processors can leverage caching:
```csharp
// ParentCompanyService caches for 60 minutes
var policyDetails = await _parentCompanyService.GetPolicyDetailsAsync(policyNumber);
```

### Mapping Configuration Caching
```csharp
private readonly Dictionary<FeedType, List<MappingConfiguration>> _cachedMappings = new();

if (_cachedMappings.ContainsKey(feedType))
    return _cachedMappings[feedType];  // Use cache
```

---

## Best Practices

1. ✅ Use `ProcessorResult<T>` for all processor methods
2. ✅ Implement `SupportsType()` correctly for strategy selection
3. ✅ Log all processing steps
4. ✅ Handle partial enrichment gracefully
5. ✅ Validate enriched data before mapping
6. ✅ Use async/await throughout
7. ✅ Dispose resources properly

---

**Project Type**: Class Library (.NET 8)
**Dependencies**: Domain, FluentValidation, MediatR, Logging
**Target Framework**: net8.0
