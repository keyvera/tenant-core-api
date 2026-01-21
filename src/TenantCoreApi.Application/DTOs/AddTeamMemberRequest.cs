namespace TenantCoreApi.Application.DTOs;

/// <summary>
/// Request DTO for adding a member to a team.
/// </summary>
public class AddTeamMemberRequest
{
    public Guid UserId { get; set; }
}
