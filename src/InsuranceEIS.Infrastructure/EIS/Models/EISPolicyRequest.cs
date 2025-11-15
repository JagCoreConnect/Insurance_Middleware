namespace InsuranceEIS.Infrastructure.EIS.Models;

public class EISPolicyRequest
{
    public string PolicyNumber { get; set; } = string.Empty;
    public string PolicyHolderName { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public decimal Premium { get; set; }
    public List<EISCoverage> Coverages { get; set; } = new();
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

public class EISCoverage
{
    public string CoverageType { get; set; } = string.Empty;
    public decimal Limit { get; set; }
    public decimal Deductible { get; set; }
}
