# GitHub Copilot Prompts for XML Services

## XmlParserService - Complete Prompt

```
Create XmlParserService implementing IXmlParserService with:

1. Generic method ParseAndValidateAsync<T> where T : class, IFeedModel, new()
   - Use XmlSerializer for deserialization
   - XmlReaderSettings: Async=true, IgnoreWhitespace=true, DtdProcessing.Prohibit, XmlResolver=null
   - Validate model.FeedType matches feedType parameter
   - Return (bool IsValid, T ParsedData, List<string> Errors)

2. Legacy method ParseAndValidateAsync (returns Dictionary<string, object>)
   - Files >5MB: use streaming XmlReader with ParseWithStreamingAsync()
   - Files <5MB: use XDocument.Parse()
   - Dictionary keys: "Parent.Child" for nested, "Element@attr" for attributes
   - Validate required fields by FeedType

3. IdentifyFeedType(string xmlContent)
   - Parse root element, pattern match to FeedType enum

Dependencies: ILogger<XmlParserService>
Namespaces: System.Xml, System.Xml.Linq, System.Xml.Serialization, System.Text

Required field validation by FeedType:
- Policy: PolicyNumber, EffectiveDate
- Billing: PolicyNumber, BillingDate, Amount
- Claims: ClaimNumber, PolicyNumber, LossDate
- Payment: PolicyNumber, PaymentAmount, PaymentDate
```

---

## XsdValidationService - Complete Prompt

```
Create XsdValidationService implementing IXsdValidationService with:

1. ValidateAgainstSchemaAsync(string xmlContent, FeedType feedType, CancellationToken)
   - XmlReaderSettings: ValidationType.Schema, DtdProcessing.Prohibit, XmlResolver=null
   - Use XmlSchemaSet from schema cache
   - ValidationEventHandler collects errors: "Line {line}, Position {pos}: {message}"
   - Return (bool IsValid, List<string> ValidationErrors)

2. LoadSchemas(string schemaDirectory)
   - Scan *.xsd files, parse filename for FeedType (e.g., "Policy.xsd" → FeedType.Policy)
   - Load into ConcurrentDictionary<FeedType, XmlSchemaSet>
   - Compile schemas

Dependencies: ILogger<XsdValidationService>
Fields: ConcurrentDictionary<FeedType, XmlSchemaSet> _schemaCache
```

---

## Supporting Code

### Interfaces

```csharp
public interface IXmlParserService
{
    Task<(bool IsValid, T ParsedData, List<string> Errors)> ParseAndValidateAsync<T>(
        string xmlContent, FeedType feedType, CancellationToken cancellationToken = default)
        where T : class, IFeedModel, new();

    Task<(bool IsValid, Dictionary<string, object> ParsedData, List<string> Errors)> ParseAndValidateAsync(
        string xmlContent, FeedType feedType, CancellationToken cancellationToken = default);

    FeedType IdentifyFeedType(string xmlContent);
}

public interface IXsdValidationService
{
    Task<(bool IsValid, List<string> ValidationErrors)> ValidateAgainstSchemaAsync(
        string xmlContent, FeedType feedType, CancellationToken cancellationToken = default);

    void LoadSchemas(string schemaDirectory);
}

public interface IFeedModel
{
    FeedType FeedType { get; }
}
```

### Domain Model Example

```csharp
[XmlRoot("PolicyFeed")]
public class PolicyFeedModel : IFeedModel
{
    [XmlIgnore]
    public FeedType FeedType => FeedType.Policy;

    [XmlElement("PolicyNumber")]
    public string PolicyNumber { get; set; } = string.Empty;

    [XmlElement("EffectiveDate")]
    public DateTime EffectiveDate { get; set; }

    [XmlElement("Premium")]
    public decimal? Premium { get; set; }

    [XmlArray("Coverages")]
    [XmlArrayItem("Coverage")]
    public List<CoverageInfo> Coverages { get; set; } = new();
}

public class CoverageInfo
{
    [XmlElement("CoverageCode")]
    public string CoverageCode { get; set; } = string.Empty;

    [XmlElement("Limit")]
    public decimal? Limit { get; set; }

    [XmlElement("Deductible")]
    public decimal? Deductible { get; set; }
}
```

---

## Quick Usage

**Option 1 - Copilot Chat**: Copy prompt, paste in chat, accept code

**Option 2 - Inline**: Add as TODO comment above class, let Copilot autocomplete

**Option 3 - Command**: Select prompt → Cmd+I (Mac) or Ctrl+I (Windows) → Generate
