using NServiceBus;

namespace InsuranceEIS.Messages.Events;

public class EnrichmentCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
    public string EnrichedDataJson { get; set; } = string.Empty;
    public List<string> Warnings { get; set; } = new();
    public Guid CorrelationId { get; set; }
}
