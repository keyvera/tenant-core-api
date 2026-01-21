using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for listing roles.
/// </summary>
public interface IListRolesUseCase
{
    Task<PagedResponse<RoleDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default);
}
