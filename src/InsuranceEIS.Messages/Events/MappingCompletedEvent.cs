using NServiceBus;

namespace InsuranceEIS.Messages.Events;

public class MappingCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
    public string MappedDataJson { get; set; } = string.Empty;
    public int FeedType { get; set; }
    public Guid CorrelationId { get; set; }
}
