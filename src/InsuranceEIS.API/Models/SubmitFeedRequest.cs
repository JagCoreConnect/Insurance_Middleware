namespace InsuranceEIS.API.Models;

public class SubmitFeedRequest
{
    public string? FeedIdentifier { get; set; }
    public string XmlContent { get; set; } = string.Empty;
}
