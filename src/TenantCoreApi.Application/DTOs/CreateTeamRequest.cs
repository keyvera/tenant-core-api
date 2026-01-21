namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for creating a team.
/// </summary>
public class CreateTeamRequest
{
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
}
