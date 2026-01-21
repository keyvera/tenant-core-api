namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Permission DTO for API responses.
/// </summary>
public class PermissionDto
{
    public Guid Id { get; set; }
    
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public string Resource { get; set; } = string.Empty;
    
    public string Action { get; set; } = string.Empty;
}
