# Extensibility Guide

This guide explains how to extend the Insurance EIS Integration System to support new feed types, custom processing logic, and additional integrations.

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Adding a New Feed Type](#adding-a-new-feed-type)
3. [Creating Custom Processors](#creating-custom-processors)
4. [Registering Custom Components](#registering-custom-components)
5. [Examples](#examples)

---

## Architecture Overview

The system uses **Strategy Pattern** and **Factory Pattern** for extensibility:

```
┌─────────────────────────────────────────────────────────────┐
│                    Feed Controller (API)                    │
└──────────────────────┬──────────────────────────────────────┘
                       │
                       ▼
┌─────────────────────────────────────────────────────────────┐
│              ProcessInsuranceFeedSaga (Orchestrator)        │
└──────────────────────┬──────────────────────────────────────┘
                       │
                       ▼
┌─────────────────────────────────────────────────────────────┐
│                   ProcessorFactory                          │
│  ┌──────────────────────────────────────────────────────┐   │
│  │  Selects appropriate processor based on FeedType    │   │
│  └──────────────────────────────────────────────────────┘   │
└──────┬──────────┬──────────┬──────────┬────────────────────┘
       │          │          │          │
       ▼          ▼          ▼          ▼
   Validation  Enrichment Mapping   Execution
   Processor   Processor  Processor  Processor
```

### Key Interfaces

- **`IFeedProcessor<TInput, TOutput>`**: Base processor interface
- **`IValidationProcessor`**: XML parsing and validation
- **`IEnrichmentProcessor`**: Data enrichment from external sources
- **`IMappingProcessor`**: Data transformation to EIS format
- **`IExecutionProcessor`**: EIS API integration
- **`IProcessorFactory`**: Factory for creating processors

---

## Adding a New Feed Type

### Step 1: Add Enum Value

Edit `src/InsuranceEIS.Domain/Enums/FeedType.cs`:

```csharp
public enum FeedType
{
    Unknown = 0,
    Policy = 1,
    Billing = 2,
    Claims = 3,
    Payment = 4,
    Endorsement = 5,
    Cancellation = 6,
    Renewal = 7,
    // Add your new type
    Underwriting = 8  // NEW!
}
```

### Step 2: Create Validation Processor

Create `src/InsuranceEIS.Application/Processors/UnderwritingValidationProcessor.cs`:

```csharp
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

public class UnderwritingValidationProcessor : IValidationProcessor
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<UnderwritingValidationProcessor> _logger;

    public UnderwritingValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<UnderwritingValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(
        string input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing underwriting validation");

        // Custom validation logic for underwriting feeds
        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(
            input, feedType, cancellationToken);

        // Add custom validation rules
        if (parsedData.ContainsKey("RiskScore"))
        {
            var riskScore = int.Parse(parsedData["RiskScore"].ToString() ?? "0");
            if (riskScore < 0 || riskScore > 100)
            {
                errors.Add("RiskScore must be between 0 and 100");
                isValid = false;
            }
        }

        return new ProcessorResult<Dictionary<string, object>>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Underwriting;
}
```

### Step 3: Register Processor

Edit `src/InsuranceEIS.API/Program.cs`:

```csharp
// Register Validation Processors (Strategy Pattern)
builder.Services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, BillingValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, ClaimsValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, UnderwritingValidationProcessor>(); // NEW!
```

### Step 4: Add Mapping Configuration

Add to database seed data or via migration:

```sql
INSERT INTO MappingConfigurations (Id, FeedType, SourceField, TargetField, IsRequired, [Order], IsActive)
VALUES
    (NEWID(), 8, 'ApplicationNumber', 'applicationNumber', 1, 1, 1),
    (NEWID(), 8, 'RiskScore', 'riskScore', 1, 2, 1),
    (NEWID(), 8, 'UnderwriterName', 'underwriterName', 1, 3, 1);
```

### Step 5: Add EIS Endpoint

Edit `src/InsuranceEIS.API/appsettings.json`:

```json
{
  "EISIntegration": {
    "Endpoints": {
      "Billing": "https://eis.example.com/api/billing",
      "Policy": "https://eis.example.com/api/policy",
      "Claims": "https://eis.example.com/api/claims",
      "Payment": "https://eis.example.com/api/payment",
      "Underwriting": "https://eis.example.com/api/underwriting"  // NEW!
    }
  }
}
```

### Step 6: Update XML Parser (if needed)

Edit `src/InsuranceEIS.Application/Services/XmlParserService.cs`:

```csharp
public FeedType IdentifyFeedType(string xmlContent)
{
    try
    {
        var doc = XDocument.Parse(xmlContent);
        var rootName = doc.Root?.Name.LocalName.ToLowerInvariant();

        return rootName switch
        {
            var name when name?.Contains("policy") == true => FeedType.Policy,
            var name when name?.Contains("billing") == true => FeedType.Billing,
            var name when name?.Contains("claim") == true => FeedType.Claims,
            var name when name?.Contains("payment") == true => FeedType.Payment,
            var name when name?.Contains("underwriting") == true => FeedType.Underwriting, // NEW!
            // ... other types
            _ => FeedType.Unknown
        };
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to identify feed type");
        return FeedType.Unknown;
    }
}
```

**That's it!** Your new feed type is now fully integrated.

---

## Creating Custom Processors

### Custom Enrichment Processor

If you need feed-specific enrichment logic:

```csharp
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models;

namespace InsuranceEIS.Application.Processors;

public class UnderwritingEnrichmentProcessor : IEnrichmentProcessor
{
    private readonly IExternalUnderwritingService _underwritingService;
    private readonly ILogger<UnderwritingEnrichmentProcessor> _logger;

    public UnderwritingEnrichmentProcessor(
        IExternalUnderwritingService underwritingService,
        ILogger<UnderwritingEnrichmentProcessor> logger)
    {
        _underwritingService = underwritingService;
        _logger = logger;
    }

    public async Task<ProcessorResult<EnrichedFeedData>> ProcessAsync(
        Dictionary<string, object> input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        var enrichedData = new EnrichedFeedData
        {
            FeedIdentifier = input["ApplicationNumber"].ToString() ?? string.Empty,
            OriginalData = input,
            EnrichedAt = DateTime.UtcNow
        };

        // Custom enrichment from external underwriting system
        if (input.TryGetValue("ApplicationNumber", out var appNumber))
        {
            var uwData = await _underwritingService.GetUnderwritingDataAsync(
                appNumber.ToString() ?? string.Empty,
                cancellationToken);

            enrichedData.AdditionalEnrichments["UnderwritingData"] = uwData;
        }

        return new ProcessorResult<EnrichedFeedData>
        {
            IsSuccess = true,
            Data = enrichedData
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Underwriting;
}
```

Register in `Program.cs`:

```csharp
builder.Services.AddScoped<IEnrichmentProcessor, UnderwritingEnrichmentProcessor>();
```

The factory will automatically use this processor for Underwriting feeds!

### Custom Mapping Processor

```csharp
public class CustomMappingProcessor : IMappingProcessor
{
    private readonly ILogger<CustomMappingProcessor> _logger;

    public async Task<ProcessorResult<object>> ProcessAsync(
        EnrichedFeedData input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        // Custom mapping logic
        var eisRequest = new
        {
            applicationNumber = input.OriginalData["ApplicationNumber"],
            customField = input.AdditionalEnrichments["CustomData"],
            transformedDate = DateTime.Parse(input.OriginalData["Date"].ToString()!)
                .ToString("yyyy-MM-dd")
        };

        return new ProcessorResult<object>
        {
            IsSuccess = true,
            Data = eisRequest
        };
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Underwriting;
}
```

---

## Registering Custom Components

### Using Dependency Injection

The system uses Microsoft.Extensions.DependencyInjection:

```csharp
// In Program.cs or a custom DI extension

// Register feed-specific services
builder.Services.AddScoped<IExternalUnderwritingService, ExternalUnderwritingService>();

// Register custom processors
builder.Services.AddScoped<IValidationProcessor, CustomValidationProcessor>();
builder.Services.AddScoped<IEnrichmentProcessor, CustomEnrichmentProcessor>();
builder.Services.AddScoped<IMappingProcessor, CustomMappingProcessor>();
builder.Services.AddScoped<IExecutionProcessor, CustomExecutionProcessor>();
```

### Runtime Registration

You can also register processors at runtime:

```csharp
// Get the factory from DI
var processorFactory = serviceProvider.GetRequiredService<IProcessorFactory>();

// Register custom processor for a specific feed type
var customProcessor = new MyCustomValidationProcessor();
processorFactory.Register(FeedType.CustomType, customProcessor);
```

---

## Examples

### Example 1: Adding "Reinstatement" Feed Type

**1. Add enum:**
```csharp
Reinstatement = 9
```

**2. Create processor:**
```csharp
public class ReinstatementValidationProcessor : IValidationProcessor
{
    // Implementation...
    public bool SupportsType(FeedType feedType) => feedType == FeedType.Reinstatement;
}
```

**3. Register:**
```csharp
builder.Services.AddScoped<IValidationProcessor, ReinstatementValidationProcessor>();
```

**4. Add configuration:**
```json
{
  "EISIntegration": {
    "Endpoints": {
      "Reinstatement": "https://eis.example.com/api/reinstatement"
    }
  }
}
```

Done! The saga will automatically use it.

### Example 2: Adding Custom Validation Rules

```csharp
public class PolicyWithCreditCheckValidationProcessor : IValidationProcessor
{
    private readonly IXmlParserService _xmlParser;
    private readonly ICreditCheckService _creditCheck;

    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(
        string input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        // Standard validation
        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(
            input, feedType, cancellationToken);

        if (!isValid) return CreateFailureResult(parsedData, errors);

        // Custom credit check validation
        if (parsedData.TryGetValue("CustomerId", out var customerId))
        {
            var creditScore = await _creditCheck.GetCreditScoreAsync(
                customerId.ToString() ?? string.Empty);

            if (creditScore < 600)
            {
                errors.Add("Customer credit score below minimum threshold");
                isValid = false;
            }
            else
            {
                parsedData["CreditScore"] = creditScore; // Add to parsed data
            }
        }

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

### Example 3: Multiple Processors for Same Feed Type

The factory supports multiple processors. It will use the **first one** that returns `SupportsType(feedType) == true`.

```csharp
// Priority: First registered = first checked
builder.Services.AddScoped<IValidationProcessor, SpecialPolicyValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, StandardPolicyValidationProcessor>();
```

Use conditional logic in `SupportsType`:

```csharp
public class SpecialPolicyValidationProcessor : IValidationProcessor
{
    public bool SupportsType(FeedType feedType)
    {
        // Only handle policy feeds with special flag
        return feedType == FeedType.Policy && /* check for special condition */;
    }
}

public class StandardPolicyValidationProcessor : IValidationProcessor
{
    public bool SupportsType(FeedType feedType)
    {
        return feedType == FeedType.Policy; // Fallback for all policy feeds
    }
}
```

---

## Best Practices

### 1. **Follow Single Responsibility**
Each processor should handle one feed type or one specific concern.

### 2. **Use Logging**
Always inject `ILogger<T>` and log important events:
```csharp
_logger.LogInformation("Processing {FeedType} validation", feedType);
_logger.LogWarning("Validation warning: {Message}", warning);
_logger.LogError(ex, "Processing failed for {FeedType}", feedType);
```

### 3. **Handle Errors Gracefully**
Return `ProcessorResult` with clear error messages:
```csharp
return new ProcessorResult<T>
{
    IsSuccess = false,
    Errors = new List<string> { "Clear error message for operators" }
};
```

### 4. **Make Configuration Data-Driven**
Store mappings, validation rules, and timeouts in the database, not hardcoded.

### 5. **Write Tests**
```csharp
[Fact]
public async Task UnderwritingProcessor_ValidData_ReturnsSuccess()
{
    // Arrange
    var processor = new UnderwritingValidationProcessor(_xmlParser, _logger);
    var xml = "<Underwriting><ApplicationNumber>UW-001</ApplicationNumber></Underwriting>";

    // Act
    var result = await processor.ProcessAsync(xml, FeedType.Underwriting);

    // Assert
    result.IsSuccess.Should().BeTrue();
}
```

---

## Summary

The system is designed for **maximum extensibility** with **minimum code changes**:

1. ✅ **Add feed type** → Update enum
2. ✅ **Create processor** → Implement `IValidationProcessor`, etc.
3. ✅ **Register** → Add to DI container
4. ✅ **Configure** → Update appsettings.json and database

The saga and factory **automatically discover and use** your new processors!

No changes needed to:
- Saga orchestration logic
- Message handlers
- Database schema (except adding mappings)
- API controllers

For questions or advanced scenarios, refer to the codebase or contact the development team.
