namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// User DTO for API responses.
/// </summary>
public class UserDto
{
    public Guid Id { get; set; }
    
    public string Email { get; set; } = string.Empty;
    
    public string? FirstName { get; set; }
    
    public string? LastName { get; set; }
    
    public bool IsActive { get; set; }
    
    public DateTime CreatedAt { get; set; }
}
