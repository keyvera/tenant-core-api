using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for creating a team.
/// </summary>
public interface ICreateTeamUseCase
{
    Task<TeamDto> ExecuteAsync(CreateTeamRequest request, CancellationToken cancellationToken = default);
}
