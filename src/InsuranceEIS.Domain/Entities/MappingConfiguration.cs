using InsuranceEIS.Domain.Common;
using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Domain.Entities;

public class MappingConfiguration : BaseEntity
{
    public FeedType FeedType { get; set; }
    public string SourceField { get; set; } = string.Empty;
    public string TargetField { get; set; } = string.Empty;
    public string? TransformRule { get; set; }
    public bool IsRequired { get; set; }
    public string? DefaultValue { get; set; }
    public int Order { get; set; }
    public bool IsActive { get; set; } = true;
}
