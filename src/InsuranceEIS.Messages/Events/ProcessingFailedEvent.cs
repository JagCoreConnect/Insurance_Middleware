using NServiceBus;

namespace InsuranceEIS.Messages.Events;

public class ProcessingFailedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public string FailureReason { get; set; } = string.Empty;
    public string FailedStep { get; set; } = string.Empty;
    public bool IsTransientError { get; set; }
    public int RetryCount { get; set; }
    public Guid CorrelationId { get; set; }
}
