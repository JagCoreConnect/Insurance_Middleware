namespace InsuranceEIS.Domain.Models;

public class PolicyDetails
{
    public string PolicyNumber { get; set; } = string.Empty;
    public string PolicyHolderName { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public decimal Premium { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<Coverage> Coverages { get; set; } = new();
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

public class Coverage
{
    public string CoverageType { get; set; } = string.Empty;
    public decimal Limit { get; set; }
    public decimal Deductible { get; set; }
    public decimal Premium { get; set; }
}
