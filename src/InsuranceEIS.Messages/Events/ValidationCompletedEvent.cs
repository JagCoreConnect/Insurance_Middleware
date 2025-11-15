using NServiceBus;

namespace InsuranceEIS.Messages.Events;

public class ValidationCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
    public Dictionary<string, object> ParsedData { get; set; } = new();
    public Guid CorrelationId { get; set; }
}
