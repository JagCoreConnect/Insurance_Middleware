namespace InsuranceEIS.Infrastructure.EIS.Models;

public class EISBillingRequest
{
    public string PolicyNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime BillingDate { get; set; }
    public string BillingType { get; set; } = string.Empty;
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}
