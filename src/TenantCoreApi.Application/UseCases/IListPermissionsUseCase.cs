using TenantCoreApi.Application.DTOs;

namespace TenantCoreApi.Application.UseCases;

/// <summary>
/// Use case interface for listing permissions.
/// </summary>
public interface IListPermissionsUseCase
{
    Task<PagedResponse<PermissionDto>> ExecuteAsync(int page = 1, int pageSize = 100, CancellationToken cancellationToken = default);
}
