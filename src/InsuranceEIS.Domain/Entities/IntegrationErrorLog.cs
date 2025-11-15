using InsuranceEIS.Domain.Common;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Entities;

public class IntegrationErrorLog : BaseEntity
{
    public string Service { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string? StackTrace { get; set; }
    public ErrorClassification Classification { get; set; }
    public DateTime Timestamp { get; set; }
    public int RetryCount { get; set; }
    public Guid? CorrelationId { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
}
