namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Response DTO for tenant domain validation.
/// </summary>
public class ValidateTenantDomainResponse
{
    /// <summary>
    /// Indicates whether the domain is valid and the tenant exists.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// The tenant information if the domain is valid.
    /// </summary>
    public TenantDto? Tenant { get; set; }

    /// <summary>
    /// Error message if validation failed.
    /// </summary>
    public string? ErrorMessage { get; set; }
}
