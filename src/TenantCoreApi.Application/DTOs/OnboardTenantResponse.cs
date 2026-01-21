namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Response DTO for tenant onboarding.
/// </summary>
public class OnboardTenantResponse
{
    public Guid TenantId { get; set; }
    
    public string TenantName { get; set; } = string.Empty;
    
    public Guid AdminUserId { get; set; }
    
    public string AdminEmail { get; set; } = string.Empty;
    
    public string KratosIdentityId { get; set; } = string.Empty;
}
