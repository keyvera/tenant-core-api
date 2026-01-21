namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// User entity representing a user within a tenant.
/// Maps to ORY Kratos Identity ID.
/// </summary>
public class User : BaseEntity
{
    public string KratosIdentityId { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string? FirstName { get; set; }
    
    public string? LastName { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public Tenant Tenant { get; set; } = null!;
    
    public ICollection<TeamMember> TeamMemberships { get; set; } = new List<TeamMember>();
    
    public ICollection<RoleAssignment> RoleAssignments { get; set; } = new List<RoleAssignment>();
}
