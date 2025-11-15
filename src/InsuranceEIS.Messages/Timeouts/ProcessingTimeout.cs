namespace InsuranceEIS.Messages.Timeouts;

public class ProcessingTimeout
{
    public Guid FeedProcessingLogId { get; set; }
    public string Step { get; set; } = string.Empty;
    public DateTime TimeoutAt { get; set; }
}
