// =============================================================================
// ApiKeySettings - API Key Configuration
// =============================================================================
// Configuration for API key authentication.
// API keys should be stored securely (Azure Key Vault, environment variables)
// and NEVER committed to source control.
// =============================================================================

namespace InsuranceEIS.API.Authentication;

/// <summary>
/// Configuration settings for API key authentication
/// </summary>
public class ApiKeySettings
{
    /// <summary>
    /// Name of the HTTP header that contains the API key
    /// Default: X-API-Key
    /// </summary>
    public string HeaderName { get; set; } = "X-API-Key";

    /// <summary>
    /// List of valid API keys
    /// In production, load from Azure Key Vault or secure configuration
    /// </summary>
    public List<ApiKeyDefinition> ValidApiKeys { get; set; } = new();
}

/// <summary>
/// Definition of a single API key with metadata
/// </summary>
public class ApiKeyDefinition
{
    /// <summary>
    /// The actual API key value (hashed in production)
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Client/application name for this API key
    /// </summary>
    public string ClientName { get; set; } = string.Empty;

    /// <summary>
    /// Optional description
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Whether this API key is currently active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Optional expiration date
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Optional roles/permissions for this API key
    /// </summary>
    public List<string> Roles { get; set; } = new();
}
