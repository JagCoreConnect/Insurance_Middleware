// =============================================================================
// ApiKeyAuthenticationHandler - API Key Authentication Handler
// =============================================================================
// This handler validates API keys provided in the X-API-Key header.
//
// SECURITY FEATURES:
// - Validates API key against configured valid keys
// - Checks key expiration
// - Checks key active status
// - Creates authenticated principal with client name and roles
// - Logs authentication attempts for security auditing
//
// USAGE:
// Clients must include a valid API key in the X-API-Key header:
// X-API-Key: your-api-key-here
// =============================================================================

using System.Security.Claims;
using System.Text.Encodings.Web;
using InsuranceEIS.API.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace InsuranceEIS.API.Authentication;

/// <summary>
/// Authentication handler for API key-based authentication
/// </summary>
public class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    private readonly ApiKeySettings _apiKeySettings;
    private readonly ILogger<ApiKeyAuthenticationHandler> _logger;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IOptions<ApiKeySettings> apiKeySettings)
        : base(options, logger, encoder)
    {
        _apiKeySettings = apiKeySettings.Value;
        _logger = logger.CreateLogger<ApiKeyAuthenticationHandler>();
    }

    /// <summary>
    /// Handle authentication - validate API key from header
    /// </summary>
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // -------------------------------------------------------------------------
        // STEP 1: Check if API Key header is present
        // -------------------------------------------------------------------------
        if (!Request.Headers.TryGetValue(Options.HeaderName, out var apiKeyHeaderValues))
        {
            _logger.LogWarning("API key header '{HeaderName}' not found in request from {RemoteIp}",
                Options.HeaderName, Request.HttpContext.Connection.RemoteIpAddress);

            return AuthenticateResult.Fail($"Missing {Options.HeaderName} header");
        }

        var providedApiKey = apiKeyHeaderValues.FirstOrDefault();

        if (string.IsNullOrWhiteSpace(providedApiKey))
        {
            _logger.LogWarning("Empty API key provided from {RemoteIp}",
                Request.HttpContext.Connection.RemoteIpAddress);

            return AuthenticateResult.Fail("Empty API key");
        }

        // -------------------------------------------------------------------------
        // STEP 2: Validate API Key
        // -------------------------------------------------------------------------
        var apiKeyDef = _apiKeySettings.ValidApiKeys
            .FirstOrDefault(k => k.Key == providedApiKey && k.IsActive);

        if (apiKeyDef == null)
        {
            _logger.LogWarning("Invalid or inactive API key attempted from {RemoteIp}. Key prefix: {KeyPrefix}",
                Request.HttpContext.Connection.RemoteIpAddress,
                providedApiKey.Length > 8 ? providedApiKey.Substring(0, 8) + "..." : "***");

            return AuthenticateResult.Fail("Invalid API key");
        }

        // -------------------------------------------------------------------------
        // STEP 3: Check API Key Expiration
        // -------------------------------------------------------------------------
        if (apiKeyDef.ExpiresAt.HasValue && apiKeyDef.ExpiresAt.Value < DateTime.UtcNow)
        {
            _logger.LogWarning("Expired API key attempted for client {ClientName} from {RemoteIp}",
                apiKeyDef.ClientName, Request.HttpContext.Connection.RemoteIpAddress);

            return AuthenticateResult.Fail("API key has expired");
        }

        // -------------------------------------------------------------------------
        // STEP 4: Create Authenticated Principal
        // -------------------------------------------------------------------------
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, apiKeyDef.ClientName),
            new Claim("ApiKeyId", apiKeyDef.ClientName), // For logging/auditing
            new Claim(ClaimTypes.NameIdentifier, apiKeyDef.ClientName)
        };

        // Add role claims
        foreach (var role in apiKeyDef.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Options.Scheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Options.Scheme);

        _logger.LogInformation("Successful API key authentication for client {ClientName} from {RemoteIp}",
            apiKeyDef.ClientName, Request.HttpContext.Connection.RemoteIpAddress);

        return await Task.FromResult(AuthenticateResult.Success(ticket));
    }

    /// <summary>
    /// Handle authentication challenge (401 Unauthorized)
    /// </summary>
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.Add("WWW-Authenticate", $"{Options.Scheme} realm=\"Insurance EIS API\"");
        Response.StatusCode = 401;

        await Response.WriteAsJsonAsync(new
        {
            error = "Unauthorized",
            message = $"Valid API key required in {Options.HeaderName} header",
            statusCode = 401
        });
    }

    /// <summary>
    /// Handle forbidden (403 Forbidden)
    /// </summary>
    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = 403;

        await Response.WriteAsJsonAsync(new
        {
            error = "Forbidden",
            message = "You do not have permission to access this resource",
            statusCode = 403
        });
    }
}
