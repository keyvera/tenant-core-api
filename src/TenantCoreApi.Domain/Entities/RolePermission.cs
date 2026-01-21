namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// RolePermission entity representing the many-to-many relationship
/// between Roles and Permissions.
/// </summary>
public class RolePermission : BaseEntity
{
    public Guid RoleId { get; set; }
    
    public Guid PermissionId { get; set; }
    
    // Navigation properties
    public Role Role { get; set; } = null!;
    
    public Permission Permission { get; set; } = null!;
}
