namespace InsuranceEIS.Infrastructure.EIS.Models;

public class EISResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
    public Dictionary<string, object> Data { get; set; } = new();
}
