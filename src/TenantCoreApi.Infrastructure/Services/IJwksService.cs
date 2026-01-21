using Microsoft.IdentityModel.Tokens;

namespace TenantCoreApi.Infrastructure.Services;

/// <summary>
/// Interface for JWKS service to enable dependency injection and testing.
/// </summary>
public interface IJwksService
{
    /// <summary>
    /// Resolves a signing key from JWKS based on the key ID (kid) from the token header.
    /// </summary>
    Task<SecurityKey?> ResolveSigningKeyAsync(
        string kratosUrl,
        string? kid,
        SecurityToken token,
        TokenValidationParameters parameters,
        CancellationToken cancellationToken = default);
}
