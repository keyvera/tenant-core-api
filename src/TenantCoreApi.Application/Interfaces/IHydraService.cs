namespace TenantCoreApi.Application.Interfaces;

/// <summary>
/// Service interface for ORY Hydra integration.
/// Handles OAuth2/OIDC token validation.
/// </summary>
public interface IHydraService
{
    /// <summary>
    /// Introspects an OAuth2 access token.
    /// </summary>
    Task<TokenIntrospectionResult?> IntrospectTokenAsync(string token, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Validates a JWT token.
    /// </summary>
    Task<bool> ValidateJwtAsync(string token, CancellationToken cancellationToken = default);
}

/// <summary>
/// Token introspection result from Hydra.
/// </summary>
public class TokenIntrospectionResult
{
    public bool Active { get; set; }
    
    public string? Sub { get; set; }
    
    public Dictionary<string, object>? Ext { get; set; }
}
