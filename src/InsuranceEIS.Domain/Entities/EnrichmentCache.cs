using InsuranceEIS.Domain.Common;

namespace InsuranceEIS.Domain.Entities;

public class EnrichmentCache : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string Source { get; set; } = string.Empty;
}
