using InsuranceEIS.Domain.Common;

namespace InsuranceEIS.Domain.Entities;

public class ProcessingAudit : BaseEntity
{
    public Guid FeedProcessingLogId { get; set; }
    public Guid? SagaId { get; set; }
    public string Step { get; set; } = string.Empty;
    public string? Input { get; set; }
    public string? Output { get; set; }
    public DateTime Timestamp { get; set; }
    public int DurationMs { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }

    public FeedProcessingLog? FeedProcessingLog { get; set; }
}
