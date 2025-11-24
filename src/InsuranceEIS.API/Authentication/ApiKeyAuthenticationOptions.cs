using Microsoft.AspNetCore.Authentication;

namespace InsuranceEIS.API.Authentication;

/// <summary>
/// Authentication options for API key authentication scheme
/// </summary>
public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    /// <summary>
    /// Scheme name
    /// </summary>
    public const string DefaultScheme = "ApiKey";

    /// <summary>
    /// API key header name
    /// </summary>
    public string HeaderName { get; set; } = "X-API-Key";
}
