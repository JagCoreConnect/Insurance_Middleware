using NServiceBus;

namespace InsuranceEIS.Messages.Commands;

public class ValidateFeedCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public string RawXmlContent { get; set; } = string.Empty;
    public Guid CorrelationId { get; set; }
}
