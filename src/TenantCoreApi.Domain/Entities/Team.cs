namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// Team entity representing a team within a tenant.
/// Teams can have members and role assignments.
/// </summary>
public class Team : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public Tenant Tenant { get; set; } = null!;
    
    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
    
    public ICollection<RoleAssignment> RoleAssignments { get; set; } = new List<RoleAssignment>();
}
