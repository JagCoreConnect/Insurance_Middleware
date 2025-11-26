using System.Text;
using System.Xml;
using System.Xml.Linq;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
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
