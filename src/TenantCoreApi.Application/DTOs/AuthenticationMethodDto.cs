namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// DTO representing an authentication method status.
/// </summary>
public class AuthenticationMethodDto
{
    /// <summary>
    /// Type of authentication method (e.g., "password", "totp", "webauthn").
    /// </summary>
    public string Method { get; set; } = string.Empty;
    
    /// <summary>
    /// Display name for the authentication method.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether this method is configured for the user.
    /// </summary>
    public bool IsConfigured { get; set; }
    
    /// <summary>
    /// Number of credentials of this type configured (for TOTP/WebAuthn, can have multiple).
    /// </summary>
    public int Count { get; set; }
}

/// <summary>
/// Response containing all authentication methods for a user.
/// </summary>
public class AuthenticationMethodsResponse
{
    /// <summary>
    /// List of authentication methods.
    /// </summary>
    public List<AuthenticationMethodDto> Methods { get; set; } = new();
    
    /// <summary>
    /// Whether multi-factor authentication is enabled (TOTP or WebAuthn configured).
    /// </summary>
    public bool MfaEnabled { get; set; }
}

/// <summary>
/// Request to remove an authentication method.
/// </summary>
public class RemoveAuthenticationMethodRequest
{
    /// <summary>
    /// Type of authentication method to remove (e.g., "totp", "webauthn").
    /// </summary>
    public string Method { get; set; } = string.Empty;
}
