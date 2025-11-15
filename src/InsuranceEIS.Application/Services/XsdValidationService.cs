// =============================================================================
// XsdValidationService - XML Schema (XSD) Validation
// =============================================================================
// This service validates XML feed content against predefined XSD schemas.
//
// SECURITY BENEFITS:
// - Ensures XML conforms to expected structure
// - Prevents processing of malformed or unexpected data
// - Detects data type violations early
// - Validates required fields before processing
//
// XSD schemas are embedded resources loaded at startup for performance.
// =============================================================================

using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Services;

/// <summary>
/// Service for validating XML content against XSD schemas
/// </summary>
public class XsdValidationService : IXsdValidationService
{
    private readonly ILogger<XsdValidationService> _logger;
    private readonly Dictionary<FeedType, XmlSchemaSet> _schemaCache;

    /// <summary>
    /// Constructor - loads and caches XSD schemas from embedded resources
    /// </summary>
    public XsdValidationService(ILogger<XsdValidationService> logger)
    {
        _logger = logger;
        _schemaCache = new Dictionary<FeedType, XmlSchemaSet>();

        // Load schemas at startup for performance
        LoadSchemas();
    }

    /// <summary>
    /// Validate XML content against the XSD schema for the specified feed type
    /// </summary>
    public async Task<(bool IsValid, List<string> Errors)> ValidateAsync(string xmlContent, FeedType feedType)
    {
        var errors = new List<string>();

        try
        {
            // Check if schema exists for this feed type
            if (!_schemaCache.ContainsKey(feedType))
            {
                _logger.LogWarning("No XSD schema found for feed type {FeedType}, skipping XSD validation", feedType);
                return (true, errors); // Allow processing if no schema defined
            }

            var schemaSet = _schemaCache[feedType];

            // Parse XML document
            var doc = XDocument.Parse(xmlContent);

            // Validate against schema
            doc.Validate(schemaSet, (sender, args) =>
            {
                // Callback for validation errors
                var errorMessage = $"Line {args.Exception?.LineNumber}: {args.Message}";
                errors.Add(errorMessage);

                _logger.LogWarning("XSD validation error for {FeedType}: {Error}",
                    feedType, errorMessage);
            });

            var isValid = errors.Count == 0;

            if (isValid)
            {
                _logger.LogDebug("XSD validation successful for feed type {FeedType}", feedType);
            }
            else
            {
                _logger.LogWarning("XSD validation failed for feed type {FeedType} with {ErrorCount} errors",
                    feedType, errors.Count);
            }

            return await Task.FromResult((isValid, errors));
        }
        catch (XmlException ex)
        {
            _logger.LogError(ex, "XML parsing error during XSD validation");
            errors.Add($"XML parsing error: {ex.Message}");
            return (false, errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during XSD validation for feed type {FeedType}", feedType);
            errors.Add($"Validation error: {ex.Message}");
            return (false, errors);
        }
    }

    /// <summary>
    /// Load XSD schemas from embedded resources
    /// </summary>
    private void LoadSchemas()
    {
        try
        {
            // Map feed types to their schema resource names
            var schemaMapping = new Dictionary<FeedType, string>
            {
                { FeedType.Policy, "InsuranceEIS.API.Schemas.PolicyFeed.xsd" },
                { FeedType.Billing, "InsuranceEIS.API.Schemas.BillingFeed.xsd" },
                { FeedType.Claims, "InsuranceEIS.API.Schemas.ClaimsFeed.xsd" }
            };

            // Load each schema
            foreach (var (feedType, resourceName) in schemaMapping)
            {
                try
                {
                    var schemaSet = LoadSchemaFromResource(resourceName);
                    if (schemaSet != null)
                    {
                        _schemaCache[feedType] = schemaSet;
                        _logger.LogInformation("Loaded XSD schema for feed type {FeedType}", feedType);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load XSD schema for feed type {FeedType}", feedType);
                }
            }

            _logger.LogInformation("XSD schema loading complete. Loaded {Count} schemas", _schemaCache.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading XSD schemas");
        }
    }

    /// <summary>
    /// Load an XSD schema from embedded resource
    /// </summary>
    private XmlSchemaSet? LoadSchemaFromResource(string resourceName)
    {
        // Try to load from InsuranceEIS.API assembly (where schemas are embedded)
        var apiAssembly = Assembly.Load("InsuranceEIS.API");

        using var stream = apiAssembly.GetManifestResourceStream(resourceName);

        if (stream == null)
        {
            _logger.LogWarning("Schema resource not found: {ResourceName}", resourceName);
            return null;
        }

        var schemaSet = new XmlSchemaSet();

        using var reader = XmlReader.Create(stream);
        schemaSet.Add(null, reader);
        schemaSet.Compile();

        return schemaSet;
    }
}
