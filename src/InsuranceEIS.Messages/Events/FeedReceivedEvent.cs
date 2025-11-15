using NServiceBus;

namespace InsuranceEIS.Messages.Events;

public class FeedReceivedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public int FeedType { get; set; }
    public string RawXmlContent { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }
    public Guid CorrelationId { get; set; }
}
