namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for adding a member to a team.
/// </summary>
public interface IAddTeamMemberUseCase
{
    Task ExecuteAsync(Guid teamId, Guid userId, CancellationToken cancellationToken = default);
}
