namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for creating a permission.
/// </summary>
public class CreatePermissionRequest
{
    public string Name { get; set; } = string.Empty;
    
    public string Resource { get; set; } = string.Empty;
    
    public string Action { get; set; } = string.Empty;
    
    public string? Description { get; set; }
}
