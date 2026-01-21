namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// Permission entity representing a permission definition.
/// Permissions follow the format: {resource}.{action}
/// Examples: users.create, teams.members.add, roles.assign
/// </summary>
public class Permission : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public string Resource { get; set; } = string.Empty;
    
    public string Action { get; set; } = string.Empty;
    
    public bool IsSystemPermission { get; set; } = false;
    
    // Navigation properties
    public Tenant Tenant { get; set; } = null!;
    
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
