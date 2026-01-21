using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for listing teams.
/// </summary>
public interface IListTeamsUseCase
{
    Task<PagedResponse<TeamDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default);
}
