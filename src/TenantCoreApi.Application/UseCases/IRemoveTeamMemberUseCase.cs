namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for removing a member from a team.
/// </summary>
public interface IRemoveTeamMemberUseCase
{
    Task ExecuteAsync(Guid teamId, Guid userId, CancellationToken cancellationToken = default);
}
