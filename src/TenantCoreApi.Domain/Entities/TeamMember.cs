namespace TenantCoreApi.Domain.Entities;

/// <summary>
/// TeamMember entity representing the many-to-many relationship
/// between Users and Teams.
/// </summary>
public class TeamMember : BaseEntity
{
    public Guid UserId { get; set; }
    
    public Guid TeamId { get; set; }
    
    // Navigation properties
    public User User { get; set; } = null!;
    
    public Team Team { get; set; } = null!;
}
