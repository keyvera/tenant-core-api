namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for creating a user.
/// </summary>
public class CreateUserRequest
{
    public string Email { get; set; } = string.Empty;
    
    public string Password { get; set; } = string.Empty;
    
    public string? FirstName { get; set; }
    
    public string? LastName { get; set; }
}
