namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// Role entity representing a role definition within a tenant.
/// Roles contain permissions and can be assigned to users or teams.
/// </summary>
public class Role : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public bool IsSystemRole { get; set; } = false;
    
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public Tenant Tenant { get; set; } = null!;
    
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    
    public ICollection<RoleAssignment> RoleAssignments { get; set; } = new List<RoleAssignment>();
}
