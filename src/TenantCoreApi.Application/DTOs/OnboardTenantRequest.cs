namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for tenant onboarding.
/// </summary>
public class OnboardTenantRequest
{
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public string? Domain { get; set; }
    
    public string AdminEmail { get; set; } = string.Empty;
    
    public string AdminPassword { get; set; } = string.Empty;
    
    public string? AdminFirstName { get; set; }
    
    public string? AdminLastName { get; set; }
}
