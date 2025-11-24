using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Application.Interfaces;

/// <summary>
/// Service for validating XML content against XSD schemas
/// </summary>
public interface IXsdValidationService
{
    /// <summary>
    /// Validate XML content against the XSD schema for the specified feed type
    /// </summary>
    /// <param name="xmlContent">The XML content to validate</param>
    /// <param name="feedType">The type of feed to validate against</param>
    /// <returns>Tuple containing validation result and list of errors</returns>
    Task<(bool IsValid, List<string> Errors)> ValidateAsync(string xmlContent, FeedType feedType);
}
