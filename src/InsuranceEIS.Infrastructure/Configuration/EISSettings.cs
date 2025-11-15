namespace InsuranceEIS.Infrastructure.Configuration;

public class EISSettings
{
    public Dictionary<string, string> Endpoints { get; set; } = new();
    public string ApiKey { get; set; } = string.Empty;
    public int Timeout { get; set; } = 60;
    public int MaxRetries { get; set; } = 3;
    public string AuthenticationEndpoint { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}
