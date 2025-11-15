using NServiceBus;

namespace InsuranceEIS.Messages.Commands;

public class EnrichFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public Dictionary<string, object> ParsedData { get; set; } = new();
    public Guid CorrelationId { get; set; }
}
