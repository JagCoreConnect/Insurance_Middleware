# Complete Example: Adding "Commission" Feed Type

This document provides a **complete, step-by-step example** of adding a new "Commission" feed type to the system.

## Scenario

Your insurance company needs to process commission feeds for agent compensation. The feed contains:
- Agent ID
- Policy Number
- Commission Amount
- Commission Date
- Commission Type (New Business, Renewal, Endorsement)

---

## Implementation Steps

### Step 1: Update FeedType Enum

**File:** `src/InsuranceEIS.Domain/Enums/FeedType.cs`

```csharp
namespace InsuranceEIS.Domain.Enums;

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
    Commission = 8  // ← ADD THIS
}
```

---

### Step 2: Create Commission Validation Processor

**File:** `src/InsuranceEIS.Application/Processors/CommissionValidationProcessor.cs`

```csharp
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Processors;

/// <summary>
/// Validates commission feed XML and ensures required fields are present
/// </summary>
public class CommissionValidationProcessor : IValidationProcessor
{
    private readonly IXmlParserService _xmlParser;
    private readonly ILogger<CommissionValidationProcessor> _logger;

    public CommissionValidationProcessor(
        IXmlParserService xmlParser,
        ILogger<CommissionValidationProcessor> logger)
    {
        _xmlParser = xmlParser;
        _logger = logger;
    }

    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(
        string input,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing commission feed validation");

        // Parse XML using standard parser
        var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(
            input, feedType, cancellationToken);

        // Add commission-specific validation
        if (isValid)
        {
            ValidateCommissionAmount(parsedData, errors);
            ValidateCommissionType(parsedData, errors);
        }

        isValid = errors.Count == 0;

        return new ProcessorResult<Dictionary<string, object>>
        {
            IsSuccess = isValid,
            Data = parsedData,
            Errors = errors
        };
    }

    private void ValidateCommissionAmount(Dictionary<string, object> data, List<string> errors)
    {
        if (data.TryGetValue("CommissionAmount", out var amountObj))
        {
            if (decimal.TryParse(amountObj.ToString(), out var amount))
            {
                if (amount < 0)
                {
                    errors.Add("Commission amount cannot be negative");
                }
                else if (amount > 1000000)
                {
                    errors.Add("Commission amount exceeds maximum allowed ($1,000,000)");
                }
            }
            else
            {
                errors.Add("Commission amount must be a valid decimal number");
            }
        }
    }

    private void ValidateCommissionType(Dictionary<string, object> data, List<string> errors)
    {
        if (data.TryGetValue("CommissionType", out var typeObj))
        {
            var validTypes = new[] { "NewBusiness", "Renewal", "Endorsement" };
            var type = typeObj.ToString();

            if (!validTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            {
                errors.Add($"Invalid commission type. Must be one of: {string.Join(", ", validTypes)}");
            }
        }
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Commission;
}
```

---

### Step 3: Update XML Parser to Identify Commission Feeds

**File:** `src/InsuranceEIS.Application/Services/XmlParserService.cs`

Update the `IdentifyFeedType` method:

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
            var name when name?.Contains("endorsement") == true => FeedType.Endorsement,
            var name when name?.Contains("cancellation") == true => FeedType.Cancellation,
            var name when name?.Contains("renewal") == true => FeedType.Renewal,
            var name when name?.Contains("commission") == true => FeedType.Commission, // ← ADD THIS
            _ => FeedType.Unknown
        };
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to identify feed type");
        return FeedType.Unknown;
    }
}

private List<string> GetRequiredFieldsForFeedType(FeedType feedType)
{
    return feedType switch
    {
        FeedType.Policy => new List<string> { "PolicyNumber", "EffectiveDate" },
        FeedType.Billing => new List<string> { "PolicyNumber", "BillingDate", "Amount" },
        FeedType.Claims => new List<string> { "ClaimNumber", "PolicyNumber", "LossDate" },
        FeedType.Payment => new List<string> { "PolicyNumber", "PaymentAmount", "PaymentDate" },
        FeedType.Commission => new List<string> { "AgentId", "PolicyNumber", "CommissionAmount", "CommissionDate" }, // ← ADD THIS
        _ => new List<string>()
    };
}
```

---

### Step 4: Add EIS Endpoint Configuration

**File:** `src/InsuranceEIS.API/appsettings.json`

```json
{
  "EISIntegration": {
    "Endpoints": {
      "Billing": "https://eis.example.com/api/billing",
      "Policy": "https://eis.example.com/api/policy",
      "Claims": "https://eis.example.com/api/claims",
      "Payment": "https://eis.example.com/api/payment",
      "Commission": "https://eis.example.com/api/commission"  // ← ADD THIS
    },
    "ApiKey": "your-eis-api-key",
    "Timeout": 60,
    "MaxRetries": 3
  }
}
```

---

### Step 5: Add Mapping Configuration to Database

**Create migration or run SQL:**

```sql
-- Commission feed field mappings
INSERT INTO MappingConfigurations (Id, FeedType, SourceField, TargetField, IsRequired, [Order], IsActive, TransformRule)
VALUES
    (NEWID(), 8, 'AgentId', 'agentId', 1, 1, 1, 'UPPERCASE'),
    (NEWID(), 8, 'PolicyNumber', 'policyNumber', 1, 2, 1, NULL),
    (NEWID(), 8, 'CommissionAmount', 'commissionAmount', 1, 3, 1, NULL),
    (NEWID(), 8, 'CommissionDate', 'commissionDate', 1, 4, 1, 'DATEFORMAT'),
    (NEWID(), 8, 'CommissionType', 'commissionType', 1, 5, 1, 'LOWERCASE'),
    (NEWID(), 8, 'PolicyDetails.PolicyHolderName', 'policyHolderName', 0, 6, 1, NULL);
```

---

### Step 6: Register Processor in DI Container

**File:** `src/InsuranceEIS.API/Program.cs`

```csharp
// Register Validation Processors (Strategy Pattern)
builder.Services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, BillingValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, ClaimsValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, CommissionValidationProcessor>(); // ← ADD THIS
```

---

### Step 7: (Optional) Create EIS Request Model

**File:** `src/InsuranceEIS.Infrastructure/EIS/Models/EISCommissionRequest.cs`

```csharp
namespace InsuranceEIS.Infrastructure.EIS.Models;

public class EISCommissionRequest
{
    public string AgentId { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;
    public decimal CommissionAmount { get; set; }
    public DateTime CommissionDate { get; set; }
    public string CommissionType { get; set; } = string.Empty;
    public string? PolicyHolderName { get; set; }
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}
```

---

## Testing the New Feed Type

### Step 8: Create Sample XML

**Sample commission feed:**

```xml
<CommissionFeed>
    <AgentId>AG-12345</AgentId>
    <PolicyNumber>POL-67890</PolicyNumber>
    <CommissionAmount>1500.00</CommissionAmount>
    <CommissionDate>2025-11-15</CommissionDate>
    <CommissionType>NewBusiness</CommissionType>
</CommissionFeed>
```

### Step 9: Submit via API

```bash
curl -X POST https://localhost:5001/api/feed \
  -H "Content-Type: application/json" \
  -d '{
    "feedIdentifier": "COMM-001",
    "xmlContent": "<CommissionFeed><AgentId>AG-12345</AgentId><PolicyNumber>POL-67890</PolicyNumber><CommissionAmount>1500.00</CommissionAmount><CommissionDate>2025-11-15</CommissionDate><CommissionType>NewBusiness</CommissionType></CommissionFeed>"
  }'
```

**Expected Response:**

```json
{
  "feedIdentifier": "COMM-001",
  "feedType": "Commission",
  "status": "Processing",
  "feedProcessingLogId": "guid-here"
}
```

### Step 10: Check Status

```bash
curl https://localhost:5001/api/feed/COMM-001
```

**Expected Response:**

```json
{
  "feedIdentifier": "COMM-001",
  "feedType": "Commission",
  "status": "Completed",
  "receivedAt": "2025-11-15T10:00:00Z",
  "completedAt": "2025-11-15T10:00:05Z",
  "retryCount": 0,
  "errorDetails": null
}
```

---

## What Happens Automatically

When you submit the commission feed, the system automatically:

1. ✅ **Identifies feed type** (via `XmlParserService.IdentifyFeedType`)
2. ✅ **Starts saga** (`ProcessInsuranceFeedSaga`)
3. ✅ **Validates** using `CommissionValidationProcessor`
4. ✅ **Enriches** using `GenericEnrichmentProcessor` (or custom if registered)
5. ✅ **Maps** using `GenericMappingProcessor` with database configurations
6. ✅ **Executes** via `GenericExecutionProcessor` to EIS Commission endpoint
7. ✅ **Logs** all steps to database
8. ✅ **Handles retries** if failures occur
9. ✅ **Returns status** via API

**No changes needed to:**
- Saga logic
- Message handlers
- API controllers
- Database schema (except mappings)

---

## Adding Unit Tests

**File:** `tests/InsuranceEIS.UnitTests/Processors/CommissionValidationProcessorTests.cs`

```csharp
using FluentAssertions;
using InsuranceEIS.Application.Processors;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace InsuranceEIS.UnitTests.Processors;

public class CommissionValidationProcessorTests
{
    private readonly Mock<IXmlParserService> _xmlParserMock;
    private readonly Mock<ILogger<CommissionValidationProcessor>> _loggerMock;
    private readonly CommissionValidationProcessor _sut;

    public CommissionValidationProcessorTests()
    {
        _xmlParserMock = new Mock<IXmlParserService>();
        _loggerMock = new Mock<ILogger<CommissionValidationProcessor>>();
        _sut = new CommissionValidationProcessor(_xmlParserMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessAsync_ValidCommission_ReturnsSuccess()
    {
        // Arrange
        var xml = "<CommissionFeed><AgentId>AG-123</AgentId><CommissionAmount>500</CommissionAmount></CommissionFeed>";
        var parsedData = new Dictionary<string, object>
        {
            ["AgentId"] = "AG-123",
            ["CommissionAmount"] = "500",
            ["CommissionType"] = "NewBusiness"
        };

        _xmlParserMock
            .Setup(x => x.ParseAndValidateAsync(xml, FeedType.Commission, default))
            .ReturnsAsync((true, parsedData, new List<string>()));

        // Act
        var result = await _sut.ProcessAsync(xml, FeedType.Commission);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task ProcessAsync_NegativeAmount_ReturnsFailure()
    {
        // Arrange
        var xml = "<CommissionFeed><CommissionAmount>-100</CommissionAmount></CommissionFeed>";
        var parsedData = new Dictionary<string, object>
        {
            ["CommissionAmount"] = "-100"
        };

        _xmlParserMock
            .Setup(x => x.ParseAndValidateAsync(xml, FeedType.Commission, default))
            .ReturnsAsync((true, parsedData, new List<string>()));

        // Act
        var result = await _sut.ProcessAsync(xml, FeedType.Commission);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().Contain("Commission amount cannot be negative");
    }

    [Fact]
    public void SupportsType_CommissionFeedType_ReturnsTrue()
    {
        // Act
        var supports = _sut.SupportsType(FeedType.Commission);

        // Assert
        supports.Should().BeTrue();
    }

    [Fact]
    public void SupportsType_OtherFeedType_ReturnsFalse()
    {
        // Act
        var supports = _sut.SupportsType(FeedType.Policy);

        // Assert
        supports.Should().BeFalse();
    }
}
```

---

## Summary

That's it! You've successfully added a new "Commission" feed type with:

- ✅ Custom validation logic
- ✅ Required field validation
- ✅ Business rule validation (amount limits, type validation)
- ✅ Database-driven mapping
- ✅ EIS integration endpoint
- ✅ Full saga orchestration
- ✅ Unit tests

**Total time: ~30 minutes**
**Lines of code: ~150**
**Changes to existing code: Minimal (registration only)**

The generic, extensible architecture makes adding new feed types quick and consistent!
