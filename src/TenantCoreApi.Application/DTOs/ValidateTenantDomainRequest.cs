namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for validating a tenant domain.
/// </summary>
public class ValidateTenantDomainRequest
{
    /// <summary>
    /// The domain to validate (e.g., "example.com").
    /// </summary>
    public string Domain { get; set; } = string.Empty;
}
