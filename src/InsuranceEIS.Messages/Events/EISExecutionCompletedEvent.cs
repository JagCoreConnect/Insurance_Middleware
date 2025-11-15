using NServiceBus;

namespace InsuranceEIS.Messages.Events;

public class EISExecutionCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
    public string? EISResponse { get; set; }
    public string? ErrorMessage { get; set; }
    public Guid CorrelationId { get; set; }
}
