namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Tenant DTO for API responses.
/// </summary>
public class TenantDto
{
    public Guid Id { get; set; }
    
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public string? Domain { get; set; }
    
    public bool IsActive { get; set; }
    
    public DateTime CreatedAt { get; set; }
}
