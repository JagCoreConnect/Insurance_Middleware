namespace InsuranceEIS.Domain.Models;

public class EnrichedFeedData
{
    public string FeedIdentifier { get; set; } = string.Empty;
    public Dictionary<string, object> OriginalData { get; set; } = new();
    public PolicyDetails? PolicyDetails { get; set; }
    public CustomerInfo? CustomerInfo { get; set; }
    public List<CoverageData> CoverageData { get; set; } = new();
    public Dictionary<string, object> AdditionalEnrichments { get; set; } = new();
    public DateTime EnrichedAt { get; set; }
}
