using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.Interfaces;

/// <summary>
/// Service interface for ORY Kratos integration.
/// Handles identity management operations.
/// </summary>
public interface IKratosService
{
    /// <summary>
    /// Creates a new identity in Kratos.
    /// </summary>
    Task<string> CreateIdentityAsync(CreateIdentityRequest request, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Updates identity traits in Kratos.
    /// </summary>
    Task UpdateIdentityTraitsAsync(string identityId, IdentityTraits traits, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Deactivates an identity in Kratos.
    /// </summary>
    Task DeactivateIdentityAsync(string identityId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets an identity by ID from Kratos.
    /// </summary>
    Task<KratosIdentity?> GetIdentityAsync(string identityId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets authentication methods configured for an identity.
    /// </summary>
    Task<IdentityCredentials> GetIdentityCredentialsAsync(string identityId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Removes a credential (TOTP or WebAuthn) from an identity.
    /// </summary>
    Task RemoveCredentialAsync(string identityId, string credentialType, CancellationToken cancellationToken = default);
}

/// <summary>
/// Request for creating a Kratos identity.
/// </summary>
public class CreateIdentityRequest
{
    public string Email { get; set; } = string.Empty;
    
    public string Password { get; set; } = string.Empty;
    
    public string? FirstName { get; set; }
    
    public string? LastName { get; set; }
    
    public Guid TenantId { get; set; }
    
    public List<string> Teams { get; set; } = new();
}

/// <summary>
/// Identity traits for Kratos.
/// </summary>
public class IdentityTraits
{
    public string Email { get; set; } = string.Empty;
    
    public string? FirstName { get; set; }
    
    public string? LastName { get; set; }
    
    public Guid TenantId { get; set; }
    
    public List<string> Teams { get; set; } = new();
}

/// <summary>
/// Kratos identity response.
/// </summary>
public class KratosIdentity
{
    public string Id { get; set; } = string.Empty;
    
    public IdentityTraits Traits { get; set; } = new();
    
    public bool Active { get; set; }
}

/// <summary>
/// Identity credentials information.
/// </summary>
public class IdentityCredentials
{
    public bool HasPassword { get; set; }
    
    public bool HasTotp { get; set; }
    
    public bool HasWebAuthn { get; set; }
    
    public int TotpCount { get; set; }
    
    public int WebAuthnCount { get; set; }
}
