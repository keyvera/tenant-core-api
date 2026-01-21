namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for updating a user.
/// </summary>
public class UpdateUserRequest
{
    public string? FirstName { get; set; }
    
    public string? LastName { get; set; }
    
    public bool? IsActive { get; set; }
}
