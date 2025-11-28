using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models.Feeds;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Services;

public class XmlParserService : IXmlParserService
{
    private readonly ILogger<XmlParserService> _logger;

    // Large file threshold: 5MB
    // Files larger than this will use streaming XmlReader instead of XDocument
    // to reduce memory pressure and avoid LOH (Large Object Heap) fragmentation
    private const int LargeFileSizeThreshold = 5 * 1024 * 1024; // 5MB

    public XmlParserService(ILogger<XmlParserService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Parse and validate XML to strongly-typed model using XmlSerializer
    /// </summary>
    public async Task<(bool IsValid, T ParsedData, List<string> Errors)> ParseAndValidateAsync<T>(
        string xmlContent,
        FeedType feedType,
        CancellationToken cancellationToken = default) where T : class, IFeedModel, new()
    {
        var errors = new List<string>();
        T parsedData = new T();

        try
        {
            _logger.LogInformation("Parsing XML to strongly-typed model {ModelType} for feed type {FeedType}",
                typeof(T).Name, feedType);

            var contentSize = Encoding.UTF8.GetByteCount(xmlContent);
            _logger.LogDebug("XML content size: {SizeKB} KB", contentSize / 1024);

            // Use XmlSerializer for strongly-typed deserialization
            var serializer = new System.Xml.Serialization.XmlSerializer(typeof(T));

            using var stringReader = new StringReader(xmlContent);
            using var xmlReader = XmlReader.Create(stringReader, new XmlReaderSettings
            {
                Async = true,
                IgnoreWhitespace = true,
                IgnoreComments = true,
                DtdProcessing = DtdProcessing.Prohibit, // Security: Prevent XXE attacks
                XmlResolver = null // Security: Disable external entity resolution
            });

            var result = (T?)serializer.Deserialize(xmlReader);

            if (result == null)
            {
                errors.Add("XML deserialization resulted in null object");
                _logger.LogWarning("XML deserialization failed - result is null");
                return (false, parsedData, errors);
            }

            parsedData = result;

            // Validate that the parsed model's FeedType matches the expected FeedType
            if (parsedData.FeedType != feedType)
            {
                errors.Add($"Feed type mismatch: Expected {feedType}, but model indicates {parsedData.FeedType}");
                _logger.LogWarning("Feed type mismatch: Expected {Expected}, Got {Actual}",
                    feedType, parsedData.FeedType);
            }

            // Perform basic validation (can be extended with FluentValidation)
            ValidateTypedModel(parsedData, errors);

            var isValid = errors.Count == 0;

            _logger.LogInformation(
                "Strongly-typed XML parsing completed. Valid: {IsValid}, ModelType: {ModelType}, Errors: {ErrorCount}",
                isValid, typeof(T).Name, errors.Count);

            return await Task.FromResult((isValid, parsedData, errors));
        }
        catch (InvalidOperationException ex) when (ex.InnerException is XmlException xmlEx)
        {
            _logger.LogError(ex, "XML parsing failed for type {ModelType}", typeof(T).Name);
            errors.Add($"XML parsing error: {xmlEx.Message} at line {xmlEx.LineNumber}, position {xmlEx.LinePosition}");
            return (false, parsedData, errors);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "XML deserialization failed for type {ModelType}", typeof(T).Name);
            errors.Add($"XML deserialization error: {ex.Message}");
            return (false, parsedData, errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during XML parsing for type {ModelType}", typeof(T).Name);
            errors.Add($"Unexpected error: {ex.Message}");
            return (false, parsedData, errors);
        }
    }

    /// <summary>
    /// Basic validation for strongly-typed models
    /// Can be extended with FluentValidation for more complex scenarios
    /// </summary>
    private void ValidateTypedModel<T>(T model, List<string> errors) where T : class, IFeedModel
    {
        // Basic validation - can be customized per feed type
        // For now, just check that the model is not null
        if (model == null)
        {
            errors.Add("Parsed model is null");
            return;
        }

        // Additional validation can be added here or delegated to FluentValidation
        // Example: Validate required fields based on feed type
        // This keeps the parser simple and validation logic separate
    }
    [Obsolete]
    public async Task<(bool IsValid, Dictionary<string, object> ParsedData, List<string> Errors)> ParseAndValidateAsync(
        string xmlContent,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var parsedData = new Dictionary<string, object>();

        try
        {
            var contentSize = Encoding.UTF8.GetByteCount(xmlContent);
            var isLargeFile = contentSize > LargeFileSizeThreshold;

            if (isLargeFile)
            {
                _logger.LogInformation(
                    "Large XML file detected ({SizeKB} KB), using streaming parser",
                    contentSize / 1024);

                // Use streaming XmlReader for large files to reduce memory pressure
                using var stringReader = new StringReader(xmlContent);
                using var xmlReader = XmlReader.Create(stringReader, new XmlReaderSettings
                {
                    Async = true,
                    IgnoreWhitespace = true,
                    IgnoreComments = true
                });

                await ParseWithStreamingAsync(xmlReader, parsedData, feedType, cancellationToken);
            }
            else
            {
                // Use XDocument for small files (easier to work with)
                var doc = XDocument.Parse(xmlContent);

                if (doc.Root == null)
                {
                    errors.Add("XML document has no root element");
                    return (false, parsedData, errors);
                }

                parsedData["RootElement"] = doc.Root.Name.LocalName;
                parsedData["FeedType"] = feedType.ToString();

                foreach (var element in doc.Root.Elements())
                {
                    ParseElement(element, parsedData, string.Empty);
                }
            }

            ValidateRequiredFields(parsedData, feedType, errors);

            var isValid = errors.Count == 0;

            _logger.LogInformation(
                "XML parsing completed. Valid: {IsValid}, Fields: {FieldCount}, Errors: {ErrorCount}, Method: {Method}",
                isValid, parsedData.Count, errors.Count, isLargeFile ? "Streaming" : "DOM");

            return await Task.FromResult((isValid, parsedData, errors));
        }
        catch (XmlException ex)
        {
            _logger.LogError(ex, "XML parsing failed");
            errors.Add($"XML parsing error: {ex.Message}");
            return (false, parsedData, errors);
        }
    }

    /// <summary>
    /// Parse XML using streaming XmlReader for large files
    /// Reduces memory pressure by not loading entire document into memory
    /// </summary>
    [Obsolete]
    private async Task ParseWithStreamingAsync(
        XmlReader reader,
        Dictionary<string, object> parsedData,
        FeedType feedType,
        CancellationToken cancellationToken)
    {
        var elementStack = new Stack<string>();
        string? rootElement = null;

        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    var elementName = reader.LocalName;

                    // Capture root element
                    if (rootElement == null)
                    {
                        rootElement = elementName;
                        parsedData["RootElement"] = rootElement;
                        parsedData["FeedType"] = feedType.ToString();
                    }

                    elementStack.Push(elementName);

                    // Read attributes
                    if (reader.HasAttributes)
                    {
                        while (reader.MoveToNextAttribute())
                        {
                            var attrKey = $"{string.Join(".", elementStack.Reverse())}@{reader.LocalName}";
                            parsedData[attrKey] = reader.Value;
                        }
                        reader.MoveToElement();
                    }

                    // If element is empty, pop it
                    if (reader.IsEmptyElement)
                    {
                        elementStack.Pop();
                    }
                    break;

                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                    if (elementStack.Count > 0)
                    {
                        var key = string.Join(".", elementStack.Reverse());
                        parsedData[key] = reader.Value;
                    }
                    break;

                case XmlNodeType.EndElement:
                    if (elementStack.Count > 0)
                    {
                        elementStack.Pop();
                    }
                    break;
            }
        }
    }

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
                var name when name?.Contains("billablefeed") == true => FeedType.Billable,
                _ => FeedType.Unknown
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to identify feed type");
            return FeedType.Unknown;
        }
    }

    [Obsolete]
    private void ParseElement(XElement element, Dictionary<string, object> data, string prefix)
    {
        var key = string.IsNullOrEmpty(prefix)
            ? element.Name.LocalName
            : $"{prefix}.{element.Name.LocalName}";

        if (!element.HasElements)
        {
            data[key] = element.Value;
        }
        else
        {
            foreach (var child in element.Elements())
            {
                ParseElement(child, data, key);
            }
        }

        foreach (var attr in element.Attributes())
        {
            data[$"{key}@{attr.Name.LocalName}"] = attr.Value;
        }
    }

    [Obsolete]
    private void ValidateRequiredFields(Dictionary<string, object> data, FeedType feedType, List<string> errors)
    {
        var requiredFields = GetRequiredFieldsForFeedType(feedType);

        foreach (var field in requiredFields)
        {
            if (!data.ContainsKey(field) || string.IsNullOrWhiteSpace(data[field]?.ToString()))
            {
                errors.Add($"Required field missing or empty: {field}");
            }
        }
    }

    [Obsolete]
    private List<string> GetRequiredFieldsForFeedType(FeedType feedType)
    {
        return feedType switch
        {
            FeedType.Policy => new List<string> { "PolicyNumber", "EffectiveDate" },
            FeedType.Billing => new List<string> { "PolicyNumber", "BillingDate", "Amount" },
            FeedType.Claims => new List<string> { "ClaimNumber", "PolicyNumber", "LossDate" },
            FeedType.Payment => new List<string> { "PolicyNumber", "PaymentAmount", "PaymentDate" },
            _ => new List<string>()
        };
    }
}
