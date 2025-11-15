namespace InsuranceEIS.Domain.Models;

public class CoverageData
{
    public string CoverageId { get; set; } = string.Empty;
    public string CoverageType { get; set; } = string.Empty;
    public decimal CoverageLimit { get; set; }
    public decimal Deductible { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public List<string> IncludedPerils { get; set; } = new();
    public List<string> ExcludedPerils { get; set; } = new();
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}
