# Strongly-Typed Feed Processing Guide

## Overview

The Insurance EIS Integration System now supports **strongly-typed XML processing** using C# classes instead of generic dictionaries. This provides better type safety, IntelliSense support, and easier maintenance for complex XML structures.

## Table of Contents

- [Benefits](#benefits)
- [Architecture](#architecture)
- [Feed Models](#feed-models)
- [Usage Examples](#usage-examples)
- [Migration Guide](#migration-guide)
- [Best Practices](#best-practices)

---

## Benefits

### ✅ Type Safety
- Compile-time type checking
- No more runtime errors from missing dictionary keys
- IntelliSense support in Visual Studio

### ✅ Complex Structures
- Native support for nested objects
- Lists and arrays handled automatically
- No manual dictionary parsing

### ✅ Maintainability
- Self-documenting code
- Easy to understand XML structure
- Refactoring support

### ✅ Performance
- XmlSerializer is optimized for complex structures
- No dictionary overhead
- Better memory usage for large feeds

---

## Architecture

### Component Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                  Strongly-Typed Processing Flow              │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  XML Feed                                                    │
│     ↓                                                        │
│  IXmlParserService.ParseAndValidateAsync<TFeedModel>()      │
│     ↓                                                        │
│  PolicyFeedModel / BillingFeedModel / etc.                  │
│     ↓                                                        │
│  ITypedValidationProcessor<TFeedModel>                      │
│     ↓                                                        │
│  ValidationCompletedEvent (with TypedParsedDataJson)        │
│     ↓                                                        │
│  Saga processes strongly-typed data                          │
│     ↓                                                        │
│  EIS Integration                                             │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### Dual-Mode Support

The system supports **both** approaches for backward compatibility:

| Approach | Use Case |
|----------|----------|
| **Strongly-Typed** | Large, complex XML with nested structures and lists |
| **Dictionary-based** | Simple XML, dynamic structures, legacy code |

---

## Feed Models

All feed models are located in:
- `InsuranceEIS.Domain/Models/Feeds/`
- `InsuranceEIS.Domain/Models/Billable/`

### Available Models

| Feed Type | Model Class | Description |
|-----------|-------------|-------------|
| Policy | `PolicyFeedModel` | Policy creation/updates |
| Billing | `BillingFeedModel` | Billing and invoicing |
| Claims | `ClaimsFeedModel` | Claims processing |
| Payment | `PaymentFeedModel` | Payment transactions |
| Endorsement | `EndorsementFeedModel` | Policy endorsements |
| Cancellation | `CancellationFeedModel` | Policy cancellations |
| Renewal | `RenewalFeedModel` | Policy renewals |
| Billable | `BillableFeed` | Batch billing details |

### Example: PolicyFeedModel Structure

```csharp
[XmlRoot("PolicyFeed")]
public class PolicyFeedModel : IFeedModel
{
    public string PolicyNumber { get; set; }
    public DateTime EffectiveDate { get; set; }
    public PolicyHolderInfo PolicyHolder { get; set; }
    public List<CoverageInfo> Coverages { get; set; }
    public List<InsuredPerson> InsuredPersons { get; set; }
    public List<AddressInfo> Addresses { get; set; }
    // ... more properties
}

public class CoverageInfo
{
    public string CoverageCode { get; set; }
    public string CoverageType { get; set; }
    public decimal? Limit { get; set; }
    public decimal? Deductible { get; set; }
    public decimal? Premium { get; set; }
}
```

---

## Usage Examples

### Example 1: Parse XML to Strongly-Typed Model

```csharp
// Inject the parser service
public class MyService
{
    private readonly IXmlParserService _xmlParser;

    public MyService(IXmlParserService xmlParser)
    {
        _xmlParser = xmlParser;
    }

    public async Task ProcessPolicyFeed(string xmlContent)
    {
        // Parse XML to strongly-typed PolicyFeedModel
        var (isValid, policyFeed, errors) =
            await _xmlParser.ParseAndValidateAsync<PolicyFeedModel>(
                xmlContent,
                FeedType.Policy);

        if (!isValid)
        {
            Console.WriteLine($"Validation failed: {string.Join(", ", errors)}");
            return;
        }

        // Access properties with IntelliSense
        Console.WriteLine($"Policy Number: {policyFeed.PolicyNumber}");
        Console.WriteLine($"Effective Date: {policyFeed.EffectiveDate:yyyy-MM-dd}");
        Console.WriteLine($"Premium: {policyFeed.Premium:C}");

        // Access nested objects
        if (policyFeed.PolicyHolder != null)
        {
            Console.WriteLine($"Policy Holder: {policyFeed.PolicyHolder.FirstName} {policyFeed.PolicyHolder.LastName}");
        }

        // Iterate through collections
        foreach (var coverage in policyFeed.Coverages)
        {
            Console.WriteLine($"Coverage: {coverage.CoverageType}, Limit: {coverage.Limit:C}");
        }
    }
}
```

### Example 2: Using Typed Validation Processors

```csharp
public class PolicyValidationHandler
{
    private readonly ITypedValidationProcessor<PolicyFeedModel> _validator;

    public PolicyValidationHandler(ITypedValidationProcessor<PolicyFeedModel> validator)
    {
        _validator = validator;
    }

    public async Task<ProcessorResult<PolicyFeedModel>> ValidateAsync(string xmlContent)
    {
        // Process with strongly-typed validator
        var result = await _validator.ProcessAsync(xmlContent);

        if (result.IsSuccess)
        {
            // Access typed data
            var policy = result.Data;
            Console.WriteLine($"Validated policy: {policy.PolicyNumber}");

            // Complex property access
            var totalCoverageLimit = policy.Coverages
                .Where(c => c.Limit.HasValue)
                .Sum(c => c.Limit.Value);

            Console.WriteLine($"Total coverage limit: {totalCoverageLimit:C}");
        }

        return result;
    }
}
```

### Example 3: Sample XML and Corresponding Model

**Sample Policy XML:**
```xml
<?xml version="1.0" encoding="UTF-8"?>
<PolicyFeed>
    <PolicyNumber>POL-2025-001234</PolicyNumber>
    <EffectiveDate>2025-01-01</EffectiveDate>
    <ExpirationDate>2026-01-01</ExpirationDate>
    <PolicyStatus>Active</PolicyStatus>
    <ProductCode>AUTO-STANDARD</ProductCode>
    <Premium>1200.00</Premium>

    <PolicyHolder>
        <CustomerId>CUST-567890</CustomerId>
        <FirstName>John</FirstName>
        <LastName>Doe</LastName>
        <Email>john.doe@example.com</Email>
        <Phone>555-1234</Phone>
    </PolicyHolder>

    <Coverages>
        <Coverage>
            <CoverageCode>BI</CoverageCode>
            <CoverageType>Bodily Injury</CoverageType>
            <Limit>250000</Limit>
            <Deductible>0</Deductible>
            <Premium>400.00</Premium>
        </Coverage>
        <Coverage>
            <CoverageCode>PD</CoverageCode>
            <CoverageType>Property Damage</CoverageType>
            <Limit>100000</Limit>
            <Deductible>500</Deductible>
            <Premium>300.00</Premium>
        </Coverage>
    </Coverages>

    <Addresses>
        <Address>
            <AddressType>Mailing</AddressType>
            <AddressLine1>123 Main Street</AddressLine1>
            <City>Springfield</City>
            <State>IL</State>
            <ZipCode>62701</ZipCode>
        </Address>
    </Addresses>
</PolicyFeed>
```

**Accessing the Parsed Data:**
```csharp
var (isValid, policy, errors) = await _xmlParser.ParseAndValidateAsync<PolicyFeedModel>(
    xmlContent, FeedType.Policy);

// Type-safe access
Console.WriteLine($"Policy: {policy.PolicyNumber}");
Console.WriteLine($"Policyholder: {policy.PolicyHolder.FirstName} {policy.PolicyHolder.LastName}");
Console.WriteLine($"Email: {policy.PolicyHolder.Email}");

// LINQ queries on collections
var biCoverage = policy.Coverages
    .FirstOrDefault(c => c.CoverageCode == "BI");

if (biCoverage != null)
{
    Console.WriteLine($"BI Limit: {biCoverage.Limit:C}");
}

// Address information
var mailingAddress = policy.Addresses
    .FirstOrDefault(a => a.AddressType == "Mailing");

if (mailingAddress != null)
{
    Console.WriteLine($"City: {mailingAddress.City}, State: {mailingAddress.State}");
}
```

### Example 4: Custom Validation with FluentValidation

```csharp
using FluentValidation;

public class PolicyFeedValidator : AbstractValidator<PolicyFeedModel>
{
    public PolicyFeedValidator()
    {
        RuleFor(x => x.PolicyNumber)
            .NotEmpty()
            .WithMessage("Policy number is required");

        RuleFor(x => x.EffectiveDate)
            .LessThanOrEqualTo(DateTime.Today.AddYears(1))
            .WithMessage("Effective date cannot be more than 1 year in the future");

        RuleFor(x => x.Premium)
            .GreaterThan(0)
            .When(x => x.Premium.HasValue)
            .WithMessage("Premium must be greater than 0");

        RuleFor(x => x.PolicyHolder)
            .NotNull()
            .WithMessage("Policy holder is required");

        RuleFor(x => x.Coverages)
            .NotEmpty()
            .WithMessage("At least one coverage is required");

        RuleForEach(x => x.Coverages)
            .ChildRules(coverage =>
            {
                coverage.RuleFor(c => c.CoverageCode)
                    .NotEmpty()
                    .WithMessage("Coverage code is required");

                coverage.RuleFor(c => c.Limit)
                    .GreaterThan(0)
                    .When(c => c.Limit.HasValue)
                    .WithMessage("Coverage limit must be positive");
            });
    }
}

// Usage
public async Task ValidateWithFluentValidation(PolicyFeedModel policy)
{
    var validator = new PolicyFeedValidator();
    var result = await validator.ValidateAsync(policy);

    if (!result.IsValid)
    {
        foreach (var error in result.Errors)
        {
            Console.WriteLine($"{error.PropertyName}: {error.ErrorMessage}");
        }
    }
}
```

---

## Migration Guide

### Migrating from Dictionary-Based to Strongly-Typed

**Before (Dictionary-based):**
```csharp
// Old approach
var (isValid, parsedData, errors) = await _xmlParser.ParseAndValidateAsync(
    xmlContent, FeedType.Policy);

// Access with string keys (no IntelliSense, runtime errors possible)
var policyNumber = parsedData["PolicyNumber"]?.ToString();
var effectiveDate = parsedData.ContainsKey("EffectiveDate")
    ? DateTime.Parse(parsedData["EffectiveDate"].ToString())
    : DateTime.MinValue;

// Nested data requires complex parsing
if (parsedData.ContainsKey("PolicyHolder.FirstName"))
{
    var firstName = parsedData["PolicyHolder.FirstName"]?.ToString();
}
```

**After (Strongly-typed):**
```csharp
// New approach
var (isValid, policy, errors) = await _xmlParser.ParseAndValidateAsync<PolicyFeedModel>(
    xmlContent, FeedType.Policy);

// Type-safe access with IntelliSense
var policyNumber = policy.PolicyNumber;
var effectiveDate = policy.EffectiveDate;

// Nested objects work naturally
if (policy.PolicyHolder != null)
{
    var firstName = policy.PolicyHolder.FirstName;
}
```

### Side-by-Side Comparison

| Feature | Dictionary-Based | Strongly-Typed |
|---------|-----------------|----------------|
| **Type Safety** | ❌ Runtime only | ✅ Compile-time |
| **IntelliSense** | ❌ No | ✅ Yes |
| **Nested Objects** | ❌ Manual parsing | ✅ Automatic |
| **Lists/Arrays** | ❌ Complex | ✅ Native support |
| **Null Safety** | ❌ Manual checks | ✅ Nullable types |
| **Refactoring** | ❌ Difficult | ✅ Easy |
| **Performance** | ⚠️ Dictionary overhead | ✅ Optimized |

---

## Best Practices

### 1. Use Strongly-Typed for Complex XML

If your XML has:
- Nested structures (3+ levels deep)
- Multiple lists/arrays
- 10+ fields
- Complex relationships

→ **Use strongly-typed models**

### 2. Extend Models as Needed

Add properties to feed models as your XML evolves:

```csharp
public class PolicyFeedModel : IFeedModel
{
    // Existing properties
    public string PolicyNumber { get; set; }

    // Add new optional properties
    [XmlElement("NewField")]
    public string? NewField { get; set; }

    // Add new complex types
    [XmlElement("DriverHistory")]
    public DriverHistory? DriverHistory { get; set; }
}
```

### 3. Use XML Attributes for Metadata

```csharp
[XmlAttribute("version")]
public string Version { get; set; } = "1.0";

[XmlAttribute("itemCount")]
public int ItemCount { get; set; }
```

### 4. Leverage FluentValidation

Create validators for complex business rules:

```csharp
public class PolicyFeedValidator : AbstractValidator<PolicyFeedModel>
{
    public PolicyFeedValidator()
    {
        // Field-level validation
        RuleFor(x => x.PolicyNumber).NotEmpty();

        // Business rules
        RuleFor(x => x.ExpirationDate)
            .GreaterThan(x => x.EffectiveDate)
            .WithMessage("Expiration must be after effective date");

        // Collection validation
        RuleForEach(x => x.Coverages)
            .SetValidator(new CoverageValidator());
    }
}
```

### 5. Handle Backward Compatibility

Support both approaches during migration:

```csharp
public async Task ProcessFeed(string xmlContent, FeedType feedType, bool useTypedModel = true)
{
    if (useTypedModel)
    {
        // New strongly-typed approach
        var (isValid, policy, errors) = await _xmlParser
            .ParseAndValidateAsync<PolicyFeedModel>(xmlContent, feedType);
        // ... process
    }
    else
    {
        // Legacy dictionary approach
        var (isValid, parsedData, errors) = await _xmlParser
            .ParseAndValidateAsync(xmlContent, feedType);
        // ... process
    }
}
```

---

## Troubleshooting

### Common Issues

**1. Deserialization Fails**
```
Error: There is an error in XML document (1, 1).
```

**Solution:** Check XML root element matches `[XmlRoot]` attribute:
```csharp
[XmlRoot("PolicyFeed")] // Must match XML root element
public class PolicyFeedModel { }
```

**2. Property Not Populated**
```
Property is always null or default value
```

**Solution:** Check `[XmlElement]` name matches XML:
```csharp
[XmlElement("PolicyNumber")] // Must match XML element name exactly
public string PolicyNumber { get; set; }
```

**3. List is Empty**
```
Collection not populated from XML
```

**Solution:** Use `[XmlArray]` and `[XmlArrayItem]`:
```csharp
[XmlArray("Coverages")]           // Parent element
[XmlArrayItem("Coverage")]        // Child element
public List<CoverageInfo> Coverages { get; set; } = new();
```

---

## Performance Considerations

### Memory Usage

- Strongly-typed models use **less memory** than dictionaries for complex structures
- XmlSerializer creates compiled assemblies (first-time overhead, then fast)
- For very large files (>50MB), use streaming approaches

### Serialization Performance

| XML Size | Dictionary | Strongly-Typed |
|----------|-----------|----------------|
| < 1 MB | Similar | Similar |
| 1-10 MB | Slower | **Faster** |
| 10+ MB | Much Slower | **Much Faster** |

---

## Summary

The strongly-typed approach provides:

✅ **Better Developer Experience**: IntelliSense, compile-time safety
✅ **Easier Maintenance**: Self-documenting, refactoring support
✅ **Better Performance**: Optimized for complex structures
✅ **Backward Compatible**: Dictionary approach still supported

**Recommendation**: Use strongly-typed models for all new feed types and migrate existing feeds gradually.

---

**Document Version**: 1.0
**Last Updated**: 2025-11-28
**Author**: Development Team
