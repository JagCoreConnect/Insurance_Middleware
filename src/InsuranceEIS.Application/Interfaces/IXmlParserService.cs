using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models.Feeds;

namespace InsuranceEIS.Application.Interfaces;

public interface IXmlParserService
{
    /// <summary>
    /// Parse and validate XML to strongly-typed model
    /// </summary>
    Task<(bool IsValid, T ParsedData, List<string> Errors)> ParseAndValidateAsync<T>(
        string xmlContent,
        FeedType feedType,
        CancellationToken cancellationToken = default) where T : class, IFeedModel, new();

    /// <summary>
    /// Parse and validate XML to dictionary (legacy support)
    /// </summary>
    [Obsolete]
    Task<(bool IsValid, Dictionary<string, object> ParsedData, List<string> Errors)> ParseAndValidateAsync(
        string xmlContent,
        FeedType feedType,
        CancellationToken cancellationToken = default);

    FeedType IdentifyFeedType(string xmlContent);
}
