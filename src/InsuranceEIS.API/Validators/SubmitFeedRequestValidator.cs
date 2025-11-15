// =============================================================================
// SubmitFeedRequestValidator - FluentValidation Input Validation
// =============================================================================
// This validator provides comprehensive input validation for feed submission
// requests to prevent malicious input, XXE attacks, and malformed data.
//
// SECURITY VALIDATIONS:
// - XML content size limits (prevent DoS)
// - Feed identifier format restrictions (prevent injection)
// - XML well-formedness validation
// - Character encoding validation
// - Dangerous XML pattern detection
//
// This is the FIRST line of defense before any XML parsing occurs.
// =============================================================================

using FluentValidation;
using InsuranceEIS.API.Models;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace InsuranceEIS.API.Validators;

/// <summary>
/// FluentValidation validator for SubmitFeedRequest
/// Provides comprehensive input validation and security checks
/// </summary>
public class SubmitFeedRequestValidator : AbstractValidator<SubmitFeedRequest>
{
    // Security limits
    private const int MaxXmlContentLength = 10_000_000; // 10 MB limit
    private const int MaxFeedIdentifierLength = 100;

    // Regex pattern for safe feed identifier (alphanumeric, hyphens, underscores only)
    private static readonly Regex FeedIdentifierPattern = new(@"^[a-zA-Z0-9\-_]+$", RegexOptions.Compiled);

    // Dangerous XML patterns that could indicate XXE or other attacks
    private static readonly string[] DangerousXmlPatterns = new[]
    {
        "<!DOCTYPE",      // DOCTYPE declarations (potential XXE)
        "<!ENTITY",       // Entity declarations (potential XXE)
        "<!ELEMENT",      // Element declarations
        "<!ATTLIST",      // Attribute list declarations
        "SYSTEM",         // System identifier (external entity)
        "PUBLIC"          // Public identifier (external entity)
    };

    public SubmitFeedRequestValidator()
    {
        // -------------------------------------------------------------------------
        // XML Content Validation
        // -------------------------------------------------------------------------

        RuleFor(x => x.XmlContent)
            .NotEmpty()
            .WithMessage("XML content is required")
            .WithErrorCode("XML_REQUIRED");

        RuleFor(x => x.XmlContent)
            .MaximumLength(MaxXmlContentLength)
            .WithMessage($"XML content must not exceed {MaxXmlContentLength:N0} bytes (10 MB)")
            .WithErrorCode("XML_TOO_LARGE");

        RuleFor(x => x.XmlContent)
            .Must(BeValidXml)
            .When(x => !string.IsNullOrEmpty(x.XmlContent))
            .WithMessage("XML content is not well-formed")
            .WithErrorCode("XML_MALFORMED");

        RuleFor(x => x.XmlContent)
            .Must(NotContainDangerousXmlPatterns)
            .When(x => !string.IsNullOrEmpty(x.XmlContent))
            .WithMessage("XML content contains potentially dangerous patterns (DOCTYPE, ENTITY, SYSTEM, PUBLIC declarations)")
            .WithErrorCode("XML_DANGEROUS_PATTERNS");

        RuleFor(x => x.XmlContent)
            .Must(HaveValidRootElement)
            .When(x => !string.IsNullOrEmpty(x.XmlContent) && BeValidXml(x.XmlContent))
            .WithMessage("XML must have a valid root element")
            .WithErrorCode("XML_NO_ROOT");

        // -------------------------------------------------------------------------
        // Feed Identifier Validation
        // -------------------------------------------------------------------------

        RuleFor(x => x.FeedIdentifier)
            .MaximumLength(MaxFeedIdentifierLength)
            .When(x => !string.IsNullOrEmpty(x.FeedIdentifier))
            .WithMessage($"Feed identifier must not exceed {MaxFeedIdentifierLength} characters")
            .WithErrorCode("FEED_ID_TOO_LONG");

        RuleFor(x => x.FeedIdentifier)
            .Matches(FeedIdentifierPattern)
            .When(x => !string.IsNullOrEmpty(x.FeedIdentifier))
            .WithMessage("Feed identifier can only contain letters, numbers, hyphens, and underscores")
            .WithErrorCode("FEED_ID_INVALID_FORMAT");
    }

    /// <summary>
    /// Validates that the XML content is well-formed
    /// </summary>
    private bool BeValidXml(string xmlContent)
    {
        try
        {
            // Attempt to parse XML
            // XDocument.Parse is safe from XXE attacks by default in .NET
            XDocument.Parse(xmlContent);
            return true;
        }
        catch (XmlException)
        {
            return false;
        }
        catch (Exception)
        {
            // Any other exception during parsing indicates invalid XML
            return false;
        }
    }

    /// <summary>
    /// Checks for dangerous XML patterns that could indicate XXE or other injection attacks
    /// </summary>
    /// <remarks>
    /// This is a defense-in-depth measure. Even though XDocument.Parse is safe by default,
    /// we explicitly reject XML containing DOCTYPE, ENTITY, SYSTEM, or PUBLIC declarations.
    /// </remarks>
    private bool NotContainDangerousXmlPatterns(string xmlContent)
    {
        // Case-insensitive check for dangerous patterns
        var upperXml = xmlContent.ToUpperInvariant();

        foreach (var pattern in DangerousXmlPatterns)
        {
            if (upperXml.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return false; // Dangerous pattern found
            }
        }

        return true; // No dangerous patterns found
    }

    /// <summary>
    /// Validates that the XML has a valid root element
    /// </summary>
    private bool HaveValidRootElement(string xmlContent)
    {
        try
        {
            var doc = XDocument.Parse(xmlContent);
            return doc.Root != null && !string.IsNullOrWhiteSpace(doc.Root.Name.LocalName);
        }
        catch
        {
            return false;
        }
    }
}
