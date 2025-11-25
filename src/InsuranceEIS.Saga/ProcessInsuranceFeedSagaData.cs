using InsuranceEIS.Domain.Enums;
using NServiceBus;

namespace InsuranceEIS.Saga;

public class ProcessInsuranceFeedSagaData : ContainSagaData
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public int FeedType { get; set; }
    public ProcessingStatus CurrentStatus { get; set; } = ProcessingStatus.Received;
    public DateTime ReceivedAt { get; set; }
    public string? ParsedDataJson { get; set; }
    public string? EnrichedDataJson { get; set; }
    public string? MappedDataJson { get; set; }
    public string? EISResponse { get; set; }
    public List<string> Warnings { get; set; } = new();
    public int RetryCount { get; set; }
    public DateTime? LastRetryAt { get; set; }
}
