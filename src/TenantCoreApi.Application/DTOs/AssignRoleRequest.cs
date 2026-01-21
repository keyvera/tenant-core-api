namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for assigning a role to a user or team.
/// </summary>
public class AssignRoleRequest
{
    public Guid RoleId { get; set; }
    
    public Guid? UserId { get; set; }
    
    public Guid? TeamId { get; set; }
}
