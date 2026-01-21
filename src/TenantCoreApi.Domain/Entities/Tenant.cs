namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// Tenant entity representing a multi-tenant organization.
/// This is the root entity for tenant isolation.
/// </summary>
public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public string? Domain { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public ICollection<User> Users { get; set; } = new List<User>();
    
    public ICollection<Team> Teams { get; set; } = new List<Team>();
    
    public ICollection<Role> Roles { get; set; } = new List<Role>();
    
    public ICollection<Permission> Permissions { get; set; } = new List<Permission>();
}
