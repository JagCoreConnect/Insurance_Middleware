using InsuranceEIS.Domain.Common;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Entities;

public class FeedProcessingLog : BaseEntity
{
    public string FeedIdentifier { get; set; } = string.Empty;
    public FeedType FeedType { get; set; }
    public ProcessingStatus Status { get; set; }
    public DateTime ReceivedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorDetails { get; set; }
    public string? RawXmlContent { get; set; }
    public string? EnrichedData { get; set; }
    public string? MappedData { get; set; }
    public string? EISResponse { get; set; }
    public int RetryCount { get; set; }
    public Guid? SagaId { get; set; }

    public ICollection<ProcessingAudit> ProcessingAudits { get; set; } = new List<ProcessingAudit>();
}
