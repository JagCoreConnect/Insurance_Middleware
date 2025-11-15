using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Application.Interfaces;

public interface IXmlParserService
{
    Task<(bool IsValid, Dictionary<string, object> ParsedData, List<string> Errors)> ParseAndValidateAsync(
        string xmlContent,
        FeedType feedType,
        CancellationToken cancellationToken = default);

    FeedType IdentifyFeedType(string xmlContent);
}
