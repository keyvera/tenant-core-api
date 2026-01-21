namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// RoleAssignment entity representing the assignment of a role
/// to either a User or a Team.
/// Either UserId or TeamId must be set, but not both.
/// </summary>
public class RoleAssignment : BaseEntity
{
    public Guid RoleId { get; set; }
    
    public Guid? UserId { get; set; }
    
    public Guid? TeamId { get; set; }
    
    // Navigation properties
    public Role Role { get; set; } = null!;
    
    public User? User { get; set; }
    
    public Team? Team { get; set; }
}
