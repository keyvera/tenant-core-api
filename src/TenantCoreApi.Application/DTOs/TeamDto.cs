namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Team DTO for API responses.
/// </summary>
public class TeamDto
{
    public Guid Id { get; set; }
    
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public bool IsActive { get; set; }
    
    public DateTime CreatedAt { get; set; }
}
